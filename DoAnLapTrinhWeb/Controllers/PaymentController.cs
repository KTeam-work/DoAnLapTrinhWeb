using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;
using System;
using System.Configuration;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Controllers
{
    public class PaymentController : Controller
    {
        private const string VnPayRequestPrefix = "VNP-REQ-";
        private readonly QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        internal static bool BankTransferConfigured =>
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LUMITEA_BANK_NAME")) &&
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LUMITEA_BANK_ACCOUNT")) &&
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LUMITEA_BANK_HOLDER"));

        [HttpGet]
        public ActionResult Index(string orderId)
        {
            var payment = FindOwnedPayment(orderId);
            if (payment == null || payment.payment_method != "Banking") return HttpNotFound();
            if (payment.Order.status == "Cancelled" || payment.payment_status == "Paid")
                return RedirectToAction("Result", new { orderId });
            if (!BankTransferConfigured) return new HttpStatusCodeResult(503, "Bank transfer is unavailable");

            ViewBag.OrderId = payment.order_id.Trim();
            ViewBag.Amount = payment.amount;
            ViewBag.BankName = Environment.GetEnvironmentVariable("LUMITEA_BANK_NAME");
            ViewBag.BankAccount = Environment.GetEnvironmentVariable("LUMITEA_BANK_ACCOUNT");
            ViewBag.BankHolder = Environment.GetEnvironmentVariable("LUMITEA_BANK_HOLDER");
            return View();
        }

        [HttpGet]
        public ActionResult Result(string orderId)
        {
            var payment = FindOwnedPayment(orderId);
            return payment == null ? (ActionResult)HttpNotFound() : RenderResult(payment);
        }

        [HttpGet]
        public ActionResult CreatePaymentUrl(string orderId)
        {
            orderId = orderId?.Trim();
            if (string.IsNullOrEmpty(orderId) || !OrderRules.OwnedOrders(db, RequestAccess.UserId(Session))
                .Any(o => o.order_id == orderId)) return HttpNotFound();

            string returnUrl = ConfigurationManager.AppSettings["vnp_Returnurl"];
            string gateway = ConfigurationManager.AppSettings["vnp_Url"];
            string merchant = ConfigurationManager.AppSettings["vnp_TmnCode"];
            string secret = ConfigurationManager.AppSettings["vnp_HashSecret"];
            Payment payment;
            string reference;
            DateTime issuedAtUtc;
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                }
                catch (InvalidOperationException ex)
                {
                    return ReturnFromUnavailableCheckout(orderId, ex.Message);
                }
                var order = OrderRules.LockOrder(db, orderId);
                payment = order == null ? null : db.Payments.FirstOrDefault(p => p.order_id == order.order_id &&
                    p.payment_method == "VNPay");
                if (payment == null) return HttpNotFound();
                if (payment.payment_status == "Paid" || order.status != "Pending")
                    return RedirectToAction("Result", new { orderId });

                if (!Uri.TryCreate(gateway, UriKind.Absolute, out var gatewayUri) || gatewayUri.Scheme != "https" ||
                    !Uri.TryCreate(returnUrl, UriKind.Absolute, out _) || string.IsNullOrWhiteSpace(merchant) ||
                    string.IsNullOrWhiteSpace(secret))
                    return new HttpStatusCodeResult(503, "VNPay is unavailable");

                try
                {
                    issuedAtUtc = DateTime.UtcNow;
                    issuedAtUtc = issuedAtUtc.AddTicks(-(issuedAtUtc.Ticks % TimeSpan.TicksPerSecond));
                    OrderRules.ReserveIngredients(db, order, issuedAtUtc.AddMinutes(OrderRules.VnPayHoldMinutes));
                }
                catch (InvalidOperationException ex)
                {
                    return ReturnFromUnavailableCheckout(orderId, ex.Message);
                }

                orderId = order.order_id.Trim();
                reference = orderId + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
                payment.transaction_code = VnPayRequestPrefix + reference + "|" + VnPayQueryService.VietnamTimestamp(issuedAtUtc);
                payment.payment_status = "Pending";
                db.SaveChanges();
                transaction.Commit();
            }

            var vnpay = new VnPayLibrary();
            vnpay.AddRequestData("vnp_Version", "2.1.0");
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", merchant);
            vnpay.AddRequestData("vnp_Amount", ((long)(payment.amount * 100m)).ToString(CultureInfo.InvariantCulture));
            vnpay.AddRequestData("vnp_CreateDate", VnPayQueryService.VietnamTimestamp(issuedAtUtc));
            vnpay.AddRequestData("vnp_ExpireDate", VnPayQueryService.VietnamTimestamp(issuedAtUtc.AddMinutes(OrderRules.VnPayHoldMinutes)));
            vnpay.AddRequestData("vnp_CurrCode", "VND");
            var ip = Request.UserHostAddress;
            vnpay.AddRequestData("vnp_IpAddr", string.IsNullOrEmpty(ip) || ip == "::1" ? "127.0.0.1" : ip);
            vnpay.AddRequestData("vnp_Locale", "vn");
            vnpay.AddRequestData("vnp_OrderInfo", "Thanh toan don hang LumiTea " + orderId);
            vnpay.AddRequestData("vnp_OrderType", "other");
            vnpay.AddRequestData("vnp_ReturnUrl", returnUrl);
            vnpay.AddRequestData("vnp_TxnRef", reference);
            return Redirect(vnpay.CreateRequestUrl(gateway, secret));
        }

        private ActionResult ReturnFromUnavailableCheckout(string orderId, string message)
        {
            TempData["ErrorMessage"] = message;
            return new CartService().GetCart().Count > 0
                ? RedirectToAction("Checkout", "Order")
                : RedirectToAction("Result", new { orderId });
        }

        [HttpGet]
        public ActionResult VNPayReturn()
        {
            var payload = ReadSignedCallback();
            if (payload == null) return new HttpStatusCodeResult(400);
            if (payload.Succeeded)
            {
                SettleVnPay(payload);
                QueueVnPayRecheck(payload.OrderId, payload.Reference, payload.Amount, payload.TransactionId);
            }
            if (!RequestAccess.IsActive(Session))
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });
            }
            if (!RequestAccess.IsCustomer(Session)) return new HttpStatusCodeResult(403);
            var payment = FindOwnedPayment(payload.OrderId);
            if (payment == null || payment.payment_method != "VNPay" || payment.amount != payload.Amount)
                return HttpNotFound();
            if (payload.Succeeded && IsCurrentVnPayAttempt(payment, payload.Reference))
            {
                Session[VnPaySuccessKey(payment.order_id)] = payload.Reference;
                Session[VnPayTransactionKey(payment.order_id)] = payload.TransactionId;
            }
            if (payload.Cancelled && IsCurrentVnPayAttempt(payment, payload.Reference) &&
                !Equals(Session[VnPaySuccessKey(payment.order_id)], payload.Reference) &&
                payment.payment_status != "Paid" && payment.payment_status != "Refunded")
            {
                // A signed cancellation applies only to this payment attempt. The settlement lock also protects a concurrent IPN.
                SettleVnPay(payload);
                db.Entry(payment).Reload();
                db.Entry(payment.Order).Reload();
                if (payment.Order.status == "Cancelled" && payment.payment_status != "Paid" && payment.payment_status != "Refunded")
                {
                    RestoreCheckoutIfEmpty(payment.order_id);
                    TempData["RetryVnPayOrderId"] = payment.order_id.Trim();
                    return RedirectToAction("Checkout", "Order");
                }
            }
            var reportedFailure = !payload.Succeeded && IsCurrentVnPayAttempt(payment, payload.Reference);
            return RenderResult(payment, reportedFailure ? "Failed" : null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RecheckVNPay(string orderId, bool statusOnly = false, bool returnToDetails = false)
        {
            var payment = FindOwnedPayment(orderId);
            if (payment == null || payment.payment_method != "VNPay") return HttpNotFound();
            if (!statusOnly) await ReconcilePendingVnPayAsync(payment);
            if (Request.IsAjaxRequest())
                return Json(new { finalized = payment.payment_status == "Paid" || payment.payment_status == "Refunded" });
            if (returnToDetails) return RedirectToAction("Details", "Order", new { id = payment.order_id.Trim() });
            return RedirectToAction("Result", new { orderId = payment.order_id.Trim() });
        }

        private static string VnPaySuccessKey(string orderId) => "VNPayReportedSuccess:" + orderId.Trim();
        private static string VnPayTransactionKey(string orderId) => "VNPayReportedTransaction:" + orderId.Trim();

        private static bool IsCurrentVnPayAttempt(Payment payment, string reference) =>
            !string.IsNullOrWhiteSpace(reference) && TryReadVnPayAttempt(payment.transaction_code, out var current, out _) &&
            string.Equals(current, reference, StringComparison.Ordinal);

        private async Task ReconcilePendingVnPayAsync(Payment payment)
        {
            if ((payment.payment_status != "Pending" && payment.payment_status != "Failed") ||
                !TryReadVnPayAttempt(payment.transaction_code, out var reference, out var transactionDate)) return;

            var sessionKey = "VNPayQuery:" + payment.order_id.Trim();
            var now = DateTime.UtcNow;
            if (Session[sessionKey] is DateTime lastQuery && now - lastQuery < TimeSpan.FromSeconds(10)) return;
            Session[sessionKey] = now;

            var order = payment.Order;
            var transactionId = Equals(Session[VnPaySuccessKey(payment.order_id)], reference)
                ? Session[VnPayTransactionKey(payment.order_id)] as string : null;
            await QueryAndSettleAsync(db, payment, reference, transactionDate, Request.ServerVariables["LOCAL_ADDR"], transactionId);
            db.Entry(payment).Reload();
            db.Entry(order).Reload();
        }

        private void QueueVnPayRecheck(string orderId, string reference, decimal amount, string transactionId)
        {
            if (!HostingEnvironment.IsHosted) return;
            var queued = System.Web.HttpRuntime.Cache.Add("LumiTea.VnPayBackground:" + reference, true, null,
                DateTime.UtcNow.AddSeconds(15), System.Web.Caching.Cache.NoSlidingExpiration,
                System.Web.Caching.CacheItemPriority.Normal, null);
            if (queued != null) return;

            var address = Request.ServerVariables["LOCAL_ADDR"];
            HostingEnvironment.QueueBackgroundWorkItem(async cancellationToken =>
            {
                try
                {
                    using (var context = new QUANLYBANTRASUAEntities())
                    {
                        var payment = await context.Payments.Include(p => p.Order).FirstOrDefaultAsync(p => p.order_id == orderId && p.amount == amount &&
                            p.payment_method == "VNPay" && (p.payment_status == "Pending" || p.payment_status == "Failed"), cancellationToken);
                        if (payment != null && TryReadVnPayAttempt(payment.transaction_code, out var current, out var date) && current == reference)
                            await QueryAndSettleAsync(context, payment, current, date, address, transactionId);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Background VNPay verification did not complete ({0}).", ex.GetType().Name);
                }
            });
        }

        private static async Task QueryAndSettleAsync(QUANLYBANTRASUAEntities context, Payment payment, string reference,
            string transactionDate, string address, string expectedTransactionId)
        {
            if (transactionDate == null)
            {
                // For attempts issued before timestamps were stored, recover from the reservation if available.
                var expires = context.Database.SqlQuery<DateTime?>(
                    "SELECT MAX(expires_at_utc) FROM dbo.OrderStockReservations WHERE order_id = @p0", payment.order_id).Single();
                transactionDate = VnPayQueryService.VietnamTimestamp(expires.HasValue
                    ? expires.Value.AddMinutes(-OrderRules.VnPayHoldMinutes) : payment.Order.created_at.ToUniversalTime());
            }

            var transactionId = await VnPayQueryService.FindPaidTransactionAsync(reference, transactionDate, payment.amount, address,
                expectedTransactionId);
            if (transactionId != null)
            {
                SettleVnPay(new Callback
                {
                    OrderId = payment.order_id.Trim(), Reference = reference, TransactionId = transactionId,
                    Amount = payment.amount, Succeeded = true
                });
            }

        }

        private static bool TryReadVnPayAttempt(string code, out string reference, out string transactionDate)
        {
            reference = null;
            transactionDate = null;
            if (code?.StartsWith(VnPayRequestPrefix, StringComparison.Ordinal) != true) return false;
            var values = code.Substring(VnPayRequestPrefix.Length).Split('|');
            if (values.Length > 2 || !Regex.IsMatch(values[0], @"\AOD[A-Za-z0-9]{8}(?:[A-Za-z0-9]{12})?\z")) return false;
            if (values.Length == 2 && !DateTime.TryParseExact(values[1], "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _)) return false;
            reference = values[0];
            if (values.Length == 2) transactionDate = values[1];
            return true;
        }

        private void RestoreCheckoutIfEmpty(string orderId)
        {
            var cart = new CartService();
            if (cart.GetCart().Count != 0 || (cart.PendingVnPayOrderId != null && cart.PendingVnPayOrderId != orderId.Trim())) return;

            var lines = db.OrderDetails.Include(d => d.OrderDetailToppings).Where(d => d.order_id == orderId).ToList();
            try
            {
                var items = lines.Select(line => OrderRules.PriceItem(db, line.product_id, line.size_id,
                    line.OrderDetailToppings.Select(t => t.topping_id), line.quantity, line.note)).ToList();
                if (items.Count > 0) cart.RestoreVnPayCheckout(orderId, items);
            }
            catch (InvalidOperationException)
            {
                // An item from the previous checkout is no longer available.
            }
        }

        [HttpGet]
        public JsonResult VNPayIpn()
        {
            var payload = ReadSignedCallback();
            if (payload == null) return Acknowledge("97", "Invalid signature or merchant");
            return SettleVnPay(payload);
        }

        private static JsonResult SettleVnPay(Callback payload)
        {
            try
            {
                using (var db = new QUANLYBANTRASUAEntities())
                using (var transaction = db.Database.BeginTransaction())
                {
                    WarehouseStockService.LockOrderStock(db);
                    var order = OrderRules.LockOrder(db, payload.OrderId);
                    var payment = order == null ? null : db.Payments.FirstOrDefault(p => p.order_id == order.order_id &&
                        p.payment_method == "VNPay");
                    if (payment == null) return Acknowledge("01", "Order not found");
                    if (payload.Amount != payment.amount || payment.amount != order.total_amount)
                        return Acknowledge("04", "Invalid amount");
                    if (payment.payment_status == "Paid" || payment.payment_status == "Refunded")
                    {
                        if (payload.Succeeded && payment.transaction_code != "VNP-" + payload.TransactionId)
                            System.Diagnostics.Trace.TraceWarning("A second VNPay transaction needs reconciliation.");
                        return Acknowledge("02", "Order already confirmed");
                    }
                    if (!payload.Succeeded && TryReadVnPayAttempt(payment.transaction_code, out var currentReference, out _) &&
                        currentReference != payload.Reference)
                        return Acknowledge("00", "Previous payment attempt");

                    bool confirmed = false;
                    bool needsReconciliation = false;
                    OrderStatusNotice notice = null;
                    if (payload.Succeeded)
                    {
                        string code = "VNP-" + payload.TransactionId;
                        int existing = db.Database.SqlQuery<int>(
                            "SELECT COUNT(*) FROM dbo.Payments WITH (UPDLOCK, HOLDLOCK) WHERE transaction_code = @p0", code).Single();
                        if (existing > 0) return Acknowledge("02", "Transaction already recorded");

                        if (order.status == "Pending")
                        {
                            try
                            {
                                OrderRules.ReserveIngredients(db, order);
                                order.status = "Confirmed";
                                notice = OrderRules.RecordStatus(db, order, "Pending", null);
                                confirmed = true;
                            }
                            catch (InvalidOperationException)
                            {
                                notice = OrderRules.CancelUnpaidVnPay(db, order, payment, null);
                            }
                        }
                        needsReconciliation = order.status == "Cancelled";
                        payment.payment_status = "Paid";
                        payment.transaction_code = code;
                        payment.paid_at = DateTime.Now;
                    }
                    else if (payload.Cancelled)
                    {
                        notice = OrderRules.CancelUnpaidVnPay(db, order, payment, null);
                    }
                    else if (payment.payment_status == "Pending")
                    {
                        payment.payment_status = "Failed";
                        OrderRules.ReleaseStockReservation(db, order.order_id);
                    }

                    var orderId = order.order_id.Trim();
                    if (confirmed) NotificationService.AddNewOrderNotices(db, orderId);
                    db.SaveChanges();
                    transaction.Commit();
                    notice?.QueueEmail();
                    if (needsReconciliation)
                    {
                        NotificationService.NotifyAdmins("Cần đối soát thanh toán VNPay", "Đơn #" + orderId + " đã hủy nhưng có giao dịch thanh toán.",
                            NotificationService.OrderStatusType, orderId, "Order");
                    }
                    return Acknowledge("00", "Confirm success");
                }
            }
            catch (Exception)
            {
                System.Diagnostics.Trace.TraceError("VNPay settlement could not be saved.");
                return Acknowledge("99", "Processing error");
            }
        }

        private Payment FindOwnedPayment(string orderId)
        {
            string userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId) || string.IsNullOrWhiteSpace(orderId)) return null;
            return OrderRules.OwnedOrders(db, userId).Where(o => o.order_id == orderId.Trim())
                .SelectMany(o => o.Payments).FirstOrDefault();
        }

        private ActionResult RenderResult(Payment payment, string reportedStatus = null)
        {
            var isVnPay = payment.payment_method == "VNPay";
            var successKey = VnPaySuccessKey(payment.order_id);
            var awaitingReconciliation = isVnPay && IsCurrentVnPayAttempt(payment, Session[successKey] as string) &&
                (payment.payment_status == "Pending" || payment.payment_status == "Failed");
            if (isVnPay && !awaitingReconciliation)
            {
                Session.Remove(successKey);
                Session.Remove(VnPayTransactionKey(payment.order_id));
            }
            if (isVnPay && payment.payment_status == "Paid" && payment.Order.status != "Cancelled")
                new CartService().CompleteVnPayCheckout(payment.order_id);
            ViewBag.PaymentStatus = GetDisplayStatus(payment, awaitingReconciliation, reportedStatus);
            ViewBag.AutoRecheckVNPay = awaitingReconciliation;
            ViewBag.OrderId = payment.order_id.Trim();
            ViewBag.TransactionCode = payment.transaction_code;
            ViewBag.Amount = payment.amount;
            ViewBag.Method = payment.payment_method == "VNPay" ? "VNPay" :
                payment.payment_method == "Cash" ? "Tiền mặt" : "Chuyển khoản ngân hàng";
            ViewBag.IsVnPay = isVnPay;
            ViewBag.PaidAt = payment.paid_at;
            return View("Result");
        }

        private static string GetDisplayStatus(Payment payment, bool vnpayReportedSuccess, string reportedStatus)
        {
            if (payment.Order.status == "Cancelled") return "Cancelled";
            if (payment.payment_status == "Refunded") return "Refunded";
            if (payment.payment_status == "Paid") return "Success";
            if (vnpayReportedSuccess) return "VNPayReportedSuccess";
            return reportedStatus ?? payment.payment_status;
        }

        private Callback ReadSignedCallback()
        {
            var secret = ConfigurationManager.AppSettings["vnp_HashSecret"];
            var merchant = ConfigurationManager.AppSettings["vnp_TmnCode"];
            var values = Request.QueryString;
            var hash = values["vnp_SecureHash"];
            if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(merchant) ||
                !Regex.IsMatch(hash ?? "", @"\A[0-9a-fA-F]{128}\z")) return null;

            var vnpay = new VnPayLibrary();
            foreach (var key in values.AllKeys)
            {
                if (key == null || !key.StartsWith("vnp_", StringComparison.Ordinal) ||
                    key == "vnp_SecureHash" || key == "vnp_SecureHashType") continue;
                if (values.GetValues(key).Length != 1) return null;
                vnpay.AddResponseData(key, values[key]);
            }
            if (!vnpay.ValidateSignature(hash, secret) || vnpay.GetResponseData("vnp_TmnCode") != merchant)
                return null;

            var reference = vnpay.GetResponseData("vnp_TxnRef");
            var transactionId = vnpay.GetResponseData("vnp_TransactionNo");
            var responseCode = vnpay.GetResponseData("vnp_ResponseCode");
            bool succeeded = responseCode == "00" &&
                vnpay.GetResponseData("vnp_TransactionStatus") == "00";
            if (!Regex.IsMatch(reference, @"\AOD[A-Za-z0-9]{8}(?:[A-Za-z0-9]{12})?\z") ||
                !long.TryParse(vnpay.GetResponseData("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount) ||
                amount <= 0 || (succeeded && !Regex.IsMatch(transactionId, @"\A[0-9]{1,15}\z")))
                return null;

            return new Callback
            {
                OrderId = reference.Substring(0, 10), Amount = amount / 100m, TransactionId = transactionId,
                Reference = reference, Succeeded = succeeded, Cancelled = responseCode == "24"
            };
        }

        private static JsonResult Acknowledge(string code, string message) => new JsonResult
        {
            Data = new { RspCode = code, Message = message }, JsonRequestBehavior = JsonRequestBehavior.AllowGet
        };

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }

        private sealed class Callback
        {
            internal string OrderId { get; set; }
            internal decimal Amount { get; set; }
            internal string TransactionId { get; set; }
            internal string Reference { get; set; }
            internal bool Succeeded { get; set; }
            internal bool Cancelled { get; set; }
        }
    }
}
