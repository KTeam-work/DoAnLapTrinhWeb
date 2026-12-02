using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.API
{
    [RoutePrefix("api/orders")]
    public class OrderApiController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // =========================================================
        // 1. GET: /api/orders
        // Lấy danh sách đơn hàng (Có thể truyền thêm ?customerId=... & status=...)
        // =========================================================
        [HttpGet]
        [Route("")]
        public JsonResult GetOrders(string customerId = "", string status = "")
        {
            try
            {
                var query = RequestAccess.IsStaff(Session) ? OrderRules.SubmittedOrders(db.Orders) :
                    OrderRules.OwnedOrders(db, RequestAccess.UserId(Session));

                if (!string.IsNullOrEmpty(customerId))
                {
                    query = query.Where(o => o.customer_id == customerId);
                }

                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(o => o.status == status);
                }

                var orders = query.OrderByDescending(o => o.created_at).Select(o => new
                {
                    OrderId = o.order_id,
                    CustomerId = o.customer_id,
                    TotalAmount = o.total_amount,
                    Status = o.status,
                    DeliveryType = o.delivery_type,
                    CreatedAt = o.created_at
                }).ToList();

                return Json(new { success = true, message = "Thành công", data = orders }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message, data = (object)null }, JsonRequestBehavior.AllowGet);
            }
        }

        // =========================================================
        // 2. GET: /api/orders/{id}
        // Lấy chi tiết một đơn hàng kèm theo danh sách món và topping
        // =========================================================
        [HttpGet]
        [Route("{id}")]
        public JsonResult GetOrderDetails(string id)
        {
            try
            {
                var orders = RequestAccess.IsStaff(Session) ? db.Orders.AsQueryable() :
                    OrderRules.OwnedOrders(db, RequestAccess.UserId(Session));
                var order = orders.FirstOrDefault(o => o.order_id == id);
                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng", data = (object)null }, JsonRequestBehavior.AllowGet);
                }

                var details = db.OrderDetails.Where(d => d.order_id == id).ToList().Select(d => new
                {
                    OrderDetailId = d.order_detail_id,
                    ProductId = d.product_id,
                    ProductName = d.Product?.name,
                    SizeId = d.size_id,
                    Quantity = d.quantity,
                    UnitPrice = d.unit_price_snapshot,
                    TotalPrice = d.total_price_snapshot,
                    Note = d.note,
                    Toppings = db.OrderDetailToppings
                                 .Where(t => t.order_detail_id == d.order_detail_id)
                                 .Select(t => new
                                 {
                                     ToppingId = t.topping_id,
                                     ToppingName = t.Topping != null ? t.Topping.name : null,
                                     Price = t.price_snapshot,
                                     Quantity = t.quantity
                                 }).ToList()
                }).ToList();

                var orderData = new
                {
                    OrderId = order.order_id,
                    CustomerId = order.customer_id,
                    TotalAmount = order.total_amount,
                    DiscountAmount = order.discount_amount,
                    Status = order.status,
                    Note = order.note,
                    CreatedAt = order.created_at,
                    Items = details
                };

                return Json(new { success = true, message = "Thành công", data = orderData }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message, data = (object)null }, JsonRequestBehavior.AllowGet);
            }
        }

        // =========================================================
        // 3. POST: /api/orders
        // Dành cho App/Mobile tạo đơn hàng mới (Nhận dữ liệu dạng JSON)
        // =========================================================
        [HttpPost]
        [Route("")]
        public JsonResult CreateOrder(ApiOrderRequest request)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId))
            {
                Response.StatusCode = 401;
                return Json(new { success = false, message = "Vui lòng đăng nhập." });
            }
            if (request?.Items == null || request.Items.Count == 0 || request.Items.Count > 100 ||
                request.Items.Any(i => i == null) || !OrderRules.IsDeliveryType(request.DeliveryType) ||
                !OrderRules.IsOnlinePaymentMethod(request.PaymentMethod ?? "Cash") ||
                (request.PaymentMethod == "Banking" && !DoAnLapTrinhWeb.Controllers.PaymentController.BankTransferConfigured) ||
                (request.DeliveryType == "Delivery" && string.IsNullOrWhiteSpace(request.DeliveryAddress)) ||
                (request.DeliveryAddress?.Length ?? 0) > 255 || (request.Note?.Length ?? 0) > 500)
                return Json(new { success = false, message = "Dữ liệu đơn hàng không hợp lệ." });

            Order order;
            string method = request.PaymentMethod ?? "Cash";
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                    var items = request.Items.Select(i => OrderRules.PriceItem(db, i.ProductId, i.SizeId,
                        i.Toppings?.Select(t => t?.ToppingId), i.Quantity, i.Note)).ToList();
                    var subtotal = items.Sum(i => i.TotalPrice);
                    var voucher = string.IsNullOrWhiteSpace(request.VoucherId) ? null :
                        db.Vouchers.FirstOrDefault(v => v.voucher_id == request.VoucherId.Trim());
                    var discount = string.IsNullOrWhiteSpace(request.VoucherId) ? 0m :
                        OrderRules.VoucherDiscount(voucher, subtotal, DateTime.Now);
                    var total = subtotal - discount + (request.DeliveryType == "Delivery" ? OrderRules.DeliveryFee : 0m);
                    var customerId = db.Customers.Where(c => c.user_id == userId).Select(c => c.customer_id).FirstOrDefault();

                    order = new Order
                    {
                        order_id = OrderRules.NewId("OD"), user_id = userId, customer_id = customerId,
                        warehouse_id = WarehouseStockService.GetMainWarehouseId(db),
                        bag_ingredient_id = OrderRules.GetOrderBagId(db),
                        source = "Online", delivery_type = request.DeliveryType, status = "Pending",
                        voucher_id = voucher?.voucher_id, discount_amount = discount, total_amount = total,
                        note = request.Note?.Trim(), created_at = DateTime.Now, redeemed_points = 0,
                        delivery_address = request.DeliveryType == "Delivery" ? request.DeliveryAddress.Trim() : "Nhận tại cửa hàng"
                    };
                    db.Orders.Add(order);
                    var details = OrderRules.AddLines(db, order.order_id, items);
                    OrderRules.RecordStatus(db, order, null, userId);
                    db.Payments.Add(new Payment
                    {
                        payment_id = OrderRules.NewId("PM"), order_id = order.order_id, payment_method = method,
                        amount = total, payment_status = total == 0m ? "Paid" : "Pending",
                        paid_at = total == 0m ? (DateTime?)DateTime.Now : null
                    });
                    db.SaveChanges();
                    OrderRules.ReserveIngredients(db, order,
                        method == "VNPay" && total > 0m ?
                            (DateTime?)DateTime.UtcNow.AddMinutes(OrderRules.VnPayHoldMinutes) : null, details);
                    transaction.Commit();
                }
                catch (InvalidOperationException ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    return Json(new { success = false, message = "Không thể tạo đơn. Vui lòng thử lại." });
                }
            }

            if (method != "VNPay" || order.total_amount == 0m)
                NotificationService.NotifyNewOrder(order.order_id);
            return Json(new
            {
                success = true, message = "Đã tạo đơn hàng",
                data = new
                {
                    OrderId = order.order_id, TotalAmount = order.total_amount,
                    PaymentUrl = order.total_amount == 0m || method == "Cash" ? null :
                        Url.Action(method == "VNPay" ? "CreatePaymentUrl" : "Index", "Payment", new { orderId = order.order_id })
                }
            });
        }

        [AcceptVerbs(HttpVerbs.Post | HttpVerbs.Put)]
        [Route("{id}/status", Name = "UpdateOrderStatus")]
        public JsonResult UpdateStatus(string id, string newStatus, string bankReference = null)
        {
            var actor = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(actor) || !RequestAccess.IsStaff(Session))
            {
                Response.StatusCode = 403;
                return Json(new { success = false, message = "Bạn không có quyền cập nhật đơn." });
            }
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(newStatus))
                return Json(new { success = false, message = "Mã đơn hoặc trạng thái không hợp lệ." });

            string notifyUser;
            string changedOrderId;
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                    var order = OrderRules.LockOrder(db, id.Trim());
                    if (order == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                    if (order.status == newStatus) return Json(new { success = true, message = "Trạng thái đã được cập nhật." });
                    if (!OrderRules.CanTransition(order, newStatus))
                        return Json(new { success = false, message = "Không thể chuyển sang trạng thái này." });

                    var payment = db.Payments.FirstOrDefault(p => p.order_id == order.order_id);
                    if (newStatus == "Confirmed")
                    {
                        if (payment == null || payment.amount != order.total_amount)
                            throw new InvalidOperationException("Đơn hàng chưa có giao dịch khớp.");
                        if (payment.payment_status != "Paid")
                        {
                            if (payment.payment_status != "Pending")
                                throw new InvalidOperationException("Trạng thái thanh toán hiện tại không cho phép nhận đơn.");
                            if (payment.payment_method != "Cash")
                            {
                                if (payment.payment_method != "Banking")
                                    throw new InvalidOperationException("Chờ thanh toán qua VNPay trước khi nhận đơn.");
                                var reference = bankReference?.Trim();
                                if (!RequestAccess.IsAdmin(Session) || string.IsNullOrWhiteSpace(reference) ||
                                    !Regex.IsMatch(reference, @"^[A-Za-z0-9_.-]{5,70}$"))
                                    throw new InvalidOperationException("Cần quản trị viên đối soát chuyển khoản trước khi nhận đơn.");
                                var code = "BANK-" + reference.ToUpperInvariant();
                                int used = db.Database.SqlQuery<int>(
                                    "SELECT COUNT(*) FROM dbo.Payments WITH (UPDLOCK, HOLDLOCK) WHERE transaction_code = @p0", code).Single();
                                if (used > 0) throw new InvalidOperationException("Mã giao dịch đã được dùng cho đơn khác.");
                                payment.transaction_code = code;
                                payment.payment_status = "Paid";
                                payment.paid_at = DateTime.Now;
                            }
                        }
                        OrderRules.ReserveIngredients(db, order);
                    }

                    if (newStatus == "Preparing")
                        OrderRules.ConsumeIngredientsOnce(db, order, actor);

                    if (newStatus == "Completed")
                        OrderRules.Complete(db, order, payment, actor, allowCashSettlement: true);

                    if (newStatus == "Cancelled")
                    {
                        if (payment?.payment_status == "Paid" && payment.amount > 0m)
                            throw new InvalidOperationException("Phải đối soát và xử lý hoàn tiền trước khi hủy đơn đã thanh toán.");
                        if (payment?.payment_status == "Pending") payment.payment_status = "Failed";
                        OrderRules.ReleaseStockReservation(db, order.order_id);
                        if (order.redeemed_points.GetValueOrDefault() > 0 && order.customer_id != null)
                        {
                            var customer = OrderRules.LockCustomer(db, order.customer_id);
                            if (customer != null) customer.loyalty_point += order.redeemed_points.Value;
                        }
                    }

                    var previous = order.status;
                    order.status = newStatus;
                    OrderRules.RecordStatus(db, order, previous, actor);
                    notifyUser = order.user_id ?? order.Customer?.user_id;
                    changedOrderId = order.order_id.Trim();
                    db.SaveChanges();
                    transaction.Commit();
                }
                catch (InvalidOperationException ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    return Json(new { success = false, message = "Không thể cập nhật đơn. Vui lòng thử lại." });
                }
            }

            var labels = new Dictionary<string, string>
            {
                ["Confirmed"] = "Đơn hàng đã được xác nhận", ["Preparing"] = "Đơn hàng đang pha chế",
                ["Ready"] = "Món đã sẵn sàng", ["Delivering"] = "Đơn hàng đang giao",
                ["Completed"] = "Đơn hàng hoàn tất", ["Cancelled"] = "Đơn hàng đã bị hủy"
            };
            if (!string.IsNullOrWhiteSpace(notifyUser) && labels.TryGetValue(newStatus, out var title))
                NotificationService.NotifyOrderStatus(notifyUser, changedOrderId, title);

            return Json(new { success = true, message = "Cập nhật trạng thái thành công", data = new { OrderId = changedOrderId, Status = newStatus } });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // =========================================================
    // CÁC LỚP MODEL PHỤ TRỢ CHO API
    // =========================================================
    public class ApiOrderRequest
    {
        public string CustomerId { get; set; }
        public string UserId { get; set; }
        public string DeliveryType { get; set; }
        public string DeliveryAddress { get; set; }
        public string PaymentMethod { get; set; }
        public string VoucherId { get; set; }
        public decimal DiscountAmount { get; set; }
        public string Note { get; set; }
        public List<ApiOrderDetailRequest> Items { get; set; }
    }

    public class ApiOrderDetailRequest
    {
        public string ProductId { get; set; }
        public string SizeId { get; set; }
        public int Quantity { get; set; }
        public decimal BasePrice { get; set; }
        public decimal SizePrice { get; set; }
        public string Note { get; set; }
        public List<ApiToppingRequest> Toppings { get; set; }

        public decimal TotalPrice
        {
            get
            {
                decimal toppingsTotal = Toppings != null ? Toppings.Sum(t => t.Price) : 0;
                return (BasePrice + SizePrice + toppingsTotal) * Quantity;
            }
        }
    }

    public class ApiToppingRequest
    {
        public string ToppingId { get; set; }
        public decimal Price { get; set; }
    }
}
