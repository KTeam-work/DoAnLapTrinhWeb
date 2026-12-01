using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;
using System;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Controllers
{
    public class PaymentController : Controller
    {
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
            var payment = FindOwnedPayment(orderId);
            if (payment == null || payment.payment_method != "VNPay") return HttpNotFound();
            if (payment.payment_status == "Paid" || payment.Order.status != "Pending")
                return RedirectToAction("Result", new { orderId });

            string returnUrl = ConfigurationManager.AppSettings["vnp_Returnurl"];
            string gateway = ConfigurationManager.AppSettings["vnp_Url"];
            string merchant = ConfigurationManager.AppSettings["vnp_TmnCode"];
            string secret = ConfigurationManager.AppSettings["vnp_HashSecret"];
            if (!Uri.TryCreate(gateway, UriKind.Absolute, out var gatewayUri) || gatewayUri.Scheme != "https" ||
                !Uri.TryCreate(returnUrl, UriKind.Absolute, out _) || string.IsNullOrWhiteSpace(merchant) ||
                string.IsNullOrWhiteSpace(secret))
                return new HttpStatusCodeResult(503, "VNPay is unavailable");

            orderId = payment.order_id.Trim();
            var vnpay = new VnPayLibrary();
            vnpay.AddRequestData("vnp_Version", "2.1.0");
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", merchant);
            vnpay.AddRequestData("vnp_Amount", ((long)(payment.amount * 100m)).ToString(CultureInfo.InvariantCulture));
            var vietnamTime = DateTime.UtcNow.AddHours(7);
            vnpay.AddRequestData("vnp_CreateDate", vietnamTime.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
            vnpay.AddRequestData("vnp_ExpireDate", vietnamTime.AddMinutes(15).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
            vnpay.AddRequestData("vnp_CurrCode", "VND");
            var ip = Request.UserHostAddress;
            vnpay.AddRequestData("vnp_IpAddr", string.IsNullOrEmpty(ip) || ip == "::1" ? "127.0.0.1" : ip);
            vnpay.AddRequestData("vnp_Locale", "vn");
            vnpay.AddRequestData("vnp_OrderInfo", "Thanh toan don hang LumiTea " + orderId);
            vnpay.AddRequestData("vnp_OrderType", "other");
            vnpay.AddRequestData("vnp_ReturnUrl", returnUrl);
            vnpay.AddRequestData("vnp_TxnRef", orderId + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant());
            return Redirect(vnpay.CreateRequestUrl(gateway, secret));
        }

        [HttpGet]
        public ActionResult VNPayReturn()
        {
            var payload = ReadSignedCallback();
            if (payload == null) return new HttpStatusCodeResult(400);
            if (!RequestAccess.IsActive(Session))
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Result", new { orderId = payload.OrderId }) });
            var payment = FindOwnedPayment(payload.OrderId);
            if (payment == null || payment.payment_method != "VNPay" || payment.amount != payload.Amount)
                return HttpNotFound();
            return RenderResult(payment, payload.Succeeded ? null : "Failed");
        }

        [HttpGet]
        public JsonResult VNPayIpn()
        {
            var payload = ReadSignedCallback();
            if (payload == null) return Acknowledge("97", "Invalid signature or merchant");

            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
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

                    bool confirmed = false;
                    if (payload.Succeeded)
                    {
                        string code = "VNP-" + payload.TransactionId;
                        int existing = db.Database.SqlQuery<int>(
                            "SELECT COUNT(*) FROM dbo.Payments WITH (UPDLOCK, HOLDLOCK) WHERE transaction_code = @p0", code).Single();
                        if (existing > 0) return Acknowledge("02", "Transaction already recorded");

                        payment.payment_status = "Paid";
                        payment.transaction_code = code;
                        payment.paid_at = DateTime.Now;
                        if (order.status == "Pending")
                        {
                            order.status = "Confirmed";
                            OrderRules.RecordStatus(db, order, "Pending", null);
                            confirmed = true;
                        }
                        else if (order.status == "Cancelled")
                        {
                            System.Diagnostics.Trace.TraceWarning("A cancelled order received a VNPay payment and needs reconciliation.");
                        }
                    }
                    else if (payment.payment_status == "Pending")
                    {
                        payment.payment_status = "Failed";
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    if (confirmed)
                        NotificationService.NotifyOrderStatus(order.user_id, order.order_id.Trim(), "Đơn hàng đã được xác nhận");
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
            ViewBag.PaymentStatus = payment.Order.status == "Cancelled" ? "Cancelled" :
                payment.payment_status == "Paid" ? "Success" : reportedStatus ?? payment.payment_status;
            ViewBag.OrderId = payment.order_id.Trim();
            ViewBag.TransactionCode = payment.transaction_code;
            ViewBag.Amount = payment.amount;
            ViewBag.Method = payment.payment_method == "VNPay" ? "VNPay" :
                payment.payment_method == "Cash" ? "Tiền mặt" : "Chuyển khoản ngân hàng";
            ViewBag.IsVnPay = payment.payment_method == "VNPay";
            ViewBag.PaidAt = payment.paid_at;
            return View("Result");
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
            bool succeeded = vnpay.GetResponseData("vnp_ResponseCode") == "00" &&
                vnpay.GetResponseData("vnp_TransactionStatus") == "00";
            if (!Regex.IsMatch(reference, @"\AOD[A-Za-z0-9]{8}(?:[A-Za-z0-9]{12})?\z") ||
                !long.TryParse(vnpay.GetResponseData("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount) ||
                amount <= 0 || (succeeded && !Regex.IsMatch(transactionId, @"\A[0-9]{1,15}\z")))
                return null;

            return new Callback
            {
                OrderId = reference.Substring(0, 10), Amount = amount / 100m, TransactionId = transactionId, Succeeded = succeeded
            };
        }

        private JsonResult Acknowledge(string code, string message) =>
            Json(new { RspCode = code, Message = message }, JsonRequestBehavior.AllowGet);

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
            internal bool Succeeded { get; set; }
        }
    }
}
