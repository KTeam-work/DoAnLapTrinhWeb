using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;
using System.Data.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Controllers
{
    public class OrderController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();
        private CartService cartService = new CartService();
        public class CheckoutViewModel
        {
            public List<CartItem> CartItems { get; set; }
            public decimal TotalAmount { get; set; }
            public decimal DiscountAmount { get; set; }
            public string AppliedVoucherId { get; set; }
            public string AppliedVoucherCode { get; set; }
            public bool IsBirthdayVoucher { get; set; }
            public decimal FinalAmount { get; set; }

            // Điểm tích lũy hiện có của khách (để đổi điểm khi thanh toán online)
            public int LoyaltyPoints { get; set; }

            // Thông tin khách hàng 
            public string CustomerId { get; set; }
            public string FullName { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
            public string Address { get; set; }
        }

        public class OrderHistoryViewModel
        {
            public string OrderId { get; set; }
            public DateTime CreatedAt { get; set; }
            public decimal TotalAmount { get; set; }
            public string Status { get; set; }
            public string DeliveryType { get; set; }

            // Lấy 1 hình ảnh sản phẩm đầu tiên làm ảnh đại diện cho đơn hàng
            public string FirstProductImageUrl { get; set; }
            public string FirstProductName { get; set; }
            public int OtherProductCount { get; set; }
        }

        public class OrderDetailItemViewModel
        {
            public string ProductName { get; set; }
            public string ImageUrl { get; set; }
            public string SizeName { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal TotalPrice { get; set; }
            public string Note { get; set; }
            public List<string> ToppingNames { get; set; }
        }

        public class OrderDetailViewModel
        {
            public string OrderId { get; set; }
            public DateTime CreatedAt { get; set; }
            public string Status { get; set; }
            public decimal TotalAmount { get; set; }
            public decimal DiscountAmount { get; set; }
            public string DeliveryType { get; set; }
            public string PaymentMethod { get; set; }
            public string PaymentStatus { get; set; }
            public DateTime? PaidAt { get; set; }
            public bool CanRecheckVnPay { get; set; }
            public string Address { get; set; }
            public string Note { get; set; }
            // Thông tin giao nhận
            public string CustomerName { get; set; }
            public string CustomerPhone { get; set; }


            public List<OrderDetailItemViewModel> Items { get; set; }
            public List<OrderStatusHistory> StatusHistories { get; set; }
        }
        // =========================================================
        // CÁC LỚP MODEL HỖ TRỢ CHO POS (Nhận dữ liệu JSON từ View)
        // =========================================================
        public class PosCartItem
        {
            public string ProductId { get; set; }
            public string ProductName { get; set; }
            public string SizeId { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal TotalPrice { get; set; }
            public string Note { get; set; }
            public List<string> ToppingIds { get; set; }
        }

        public class PosOrderRequest
        {
            public bool UseBag { get; set; }
            public string CustomerPhone { get; set; }
            public string CustomerName { get; set; }
            public int? PagerNumber { get; set; }
            public string PaymentMethod { get; set; }
            public decimal TotalAmount { get; set; }
            public int UsedPoints { get; set; }
            public List<PosCartItem> CartItems { get; set; }
        }
        // =========================================================
        // GET: Order/Index (Dành cho Admin và Nhân viên)
        // =========================================================
        public ActionResult Index(string status = "")
        {
            // 1. Kiểm tra trạng thái đăng nhập
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 2. Lấy quyền (Role) của người dùng từ Session
            string roleId = (Session["UserRole"]?.ToString() ?? "").Trim();

            // 3. Phân quyền: Kiểm tra nếu không phải Admin (R01) và không phải Staff (R02)
            if (roleId != "R01" && roleId != "R02")
            {
                // Khách hàng (R03) cố tình truy cập sẽ bị đẩy về trang đơn mua của họ
                return RedirectToAction("History", "Order");
            }

            ViewBag.InitialStatus = status;
            var orders = OrderRules.SubmittedOrders(db.Orders).Include(o => o.Payments)
                .OrderByDescending(o => o.created_at).ToList();

            return View(orders);
        }

        [HttpGet]
        [OutputCache(NoStore = true, Duration = 0, VaryByParam = "None")]
        public JsonResult QueueSize() => Json(new { count = OrderRules.SubmittedOrders(db.Orders).Count() }, JsonRequestBehavior.AllowGet);

        // Lấy hồ sơ Customer của tài khoản đang đăng nhập (dùng cho đổi điểm online)
        private Customer GetCurrentCustomer()
        {
            var userId = RequestAccess.UserId(Session);
            return string.IsNullOrEmpty(userId) ? null : db.Customers.FirstOrDefault(c => c.user_id == userId);
        }

        // GET: Order/Checkout
        [HttpGet]
        public ActionResult Checkout()
        {
            // 1. Bắt buộc đăng nhập
            if (Session["UserId"] == null)
            {
                TempData["WarningMessage"] = "Vui lòng đăng nhập để tiến hành đặt hàng.";
                return RedirectToAction("Login", "Account");
            }

            var retryOrderId = TempData["RetryVnPayOrderId"] as string;
            var pendingOrderId = retryOrderId ?? cartService.PendingVnPayOrderId;
            var pendingCheckout = pendingOrderId == null ? null :
                OrderRules.OwnedOrders(db, RequestAccess.UserId(Session))
                    .Include(o => o.Payments).SingleOrDefault(o => o.order_id == pendingOrderId);
            if (pendingCheckout != null && pendingCheckout.status != "Cancelled" &&
                pendingCheckout.Payments.Any(p => p.payment_method == "VNPay" && p.payment_status == "Paid"))
                return RedirectToAction("Result", "Payment", new { orderId = pendingOrderId });

            // 2. Lấy giỏ hàng từ CartService
            var cart = cartService.GetCartWithCurrentSizePrices(db);
            if (cart == null || cart.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            // 3. Lấy thông tin user thật từ DB để gán mặc định vào form giao hàng
            string currentUserId = Session["UserId"].ToString();
            var currentUser = db.Users.FirstOrDefault(u => u.user_id == currentUserId);

            ViewBag.Cart = cart;
            ViewBag.CustomerName = currentUser?.full_name ?? Session["FullName"]?.ToString();
            ViewBag.CustomerPhone = currentUser?.phone ?? "";
            var customer = GetCurrentCustomer();
            var subtotal = cart.Sum(item => item.TotalPrice);
            var canReplacePending = pendingCheckout?.status == "Pending" && pendingCheckout.user_id?.Trim() == currentUserId.Trim() &&
                pendingCheckout.Payments.Any(p => p.payment_method == "VNPay" &&
                    (p.payment_status == "Pending" || p.payment_status == "Failed"));
            var now = DateTimeOffset.Now;
            var quote = OrderRules.QuoteOnlineVoucher(db, customer, subtotal, now,
                replacedOrderId: canReplacePending ? pendingOrderId : null);
            var cancelledUnpaid = pendingCheckout?.status == "Cancelled" && pendingCheckout.Payments.Any(p =>
                p.payment_method == "VNPay" && p.payment_status == "Failed");
            if ((cancelledUnpaid || canReplacePending) && pendingCheckout.voucher_id != null)
            {
                try
                {
                    quote = OrderRules.QuoteOnlineVoucher(db, customer, subtotal, now, pendingCheckout.voucher_id,
                        canReplacePending ? pendingOrderId : null);
                }
                catch (InvalidOperationException)
                {
                    // The saved coupon can expire or no longer meet the current cart minimum.
                }
            }
            var viewModel = new CheckoutViewModel
            {
                CartItems = cart,
                TotalAmount = subtotal,
                DiscountAmount = quote.Discount,
                AppliedVoucherId = quote.Voucher?.voucher_id.Trim(),
                AppliedVoucherCode = quote.Voucher?.is_birthday == false ? quote.Voucher.code : null,
                IsBirthdayVoucher = quote.Voucher?.is_birthday == true,
                FullName = currentUser?.full_name ?? Session["FullName"]?.ToString(),
                Phone = currentUser?.phone ?? "",
                Email = currentUser?.email ?? "",
                Address = "",
                LoyaltyPoints = (customer?.loyalty_point ?? 0) +
                    (pendingCheckout?.status == "Pending" ? pendingCheckout.redeemed_points.GetValueOrDefault() : 0)
            };
            return View(viewModel);
        }

        // POST: Order/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(string deliveryType, string receiverName, string receiverPhone, string deliveryAddress, string note)
        {
            return Create(receiverName, receiverPhone, null, deliveryAddress, note, deliveryType, "Cash", null);
        }

        // =========================================================
        // POST: Order/CheckVoucher - API gọi bằng AJAX kiểm tra mã
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CheckVoucher(string code)
        {
            var voucher = string.IsNullOrWhiteSpace(code) ? null :
                db.Vouchers.FirstOrDefault(v => !v.is_birthday && v.code == code.Trim());
            try
            {
                var rank = MembershipRules.GetAccountRank(db, RequestAccess.UserId(Session));
                var subtotal = cartService.GetCartWithCurrentSizePrices(db).Sum(item => item.TotalPrice);
                var discount = OrderRules.VoucherDiscount(voucher, subtotal, DateTime.Now, rank);
                return Json(new { success = true, discountAmount = discount, voucherId = voucher.voucher_id.Trim(), message = "Đã áp dụng mã ưu đãi." });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        // =========================================================
        // POST: Order/Create - Xử lý khi khách bấm "ĐẶT HÀNG"
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string FullName, string Phone, string Email, string Address, string OrderNote,
                            string DeliveryType, string PaymentMethod, string VoucherId, int UsedPoints = 0)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login", "Account");

            var cart = cartService.GetCart();
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");
            var pendingOrderId = cartService.PendingVnPayOrderId;

            FullName = FullName?.Trim();
            Phone = Phone?.Trim();
            Address = Address?.Trim();
            OrderNote = OrderNote?.Trim();
            if (!OrderRules.IsDeliveryType(DeliveryType) || (PaymentMethod != "Cash" && PaymentMethod != "VNPay") ||
                string.IsNullOrWhiteSpace(FullName) || FullName.Length > 100 || string.IsNullOrWhiteSpace(Phone) ||
                !Regex.IsMatch(Phone, @"^\+?\d{9,15}$") || (Address?.Length ?? 0) > 255 ||
                (DeliveryType == "Delivery" && string.IsNullOrWhiteSpace(Address)) || (OrderNote?.Length ?? 0) > 250 ||
                UsedPoints < 0 || cart.Count > 100)
            {
                TempData["ErrorMessage"] = "Vui lòng kiểm tra thông tin nhận hàng, thanh toán và giỏ hàng.";
                return RedirectToAction("Checkout");
            }

            Order order;
            OrderStatusNotice cancellationNotice = null;
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                    string replacedOrderId = null;
                    if (pendingOrderId != null)
                    {
                        var previous = OrderRules.LockOrder(db, pendingOrderId);
                        if (previous != null && previous.user_id?.Trim() == userId)
                        {
                            var previousPayment = db.Payments.FirstOrDefault(p => p.order_id == pendingOrderId &&
                                p.payment_method == "VNPay");
                            if (previousPayment?.payment_status == "Paid" && previous.status != "Cancelled")
                                return RedirectToAction("Result", "Payment", new { orderId = pendingOrderId });
                            if (previousPayment != null)
                                cancellationNotice = OrderRules.CancelUnpaidVnPay(db, previous, previousPayment, userId);
                            if (previous.status == "Cancelled") replacedOrderId = previous.order_id;
                        }
                    }

                    var items = cart.Select(item => OrderRules.PriceItem(db, item.ProductId, item.SizeId,
                        item.Toppings?.Select(t => t.ToppingId), item.Quantity, item.Note)).ToList();
                    var subtotal = items.Sum(i => i.TotalPrice);
                    var customerId = db.Customers.Where(c => c.user_id == userId).Select(c => c.customer_id).FirstOrDefault();
                    var customer = customerId == null ? null : OrderRules.LockCustomer(db, customerId);
                    var now = DateTimeOffset.Now;
                    var quote = OrderRules.QuoteOnlineVoucher(db, customer, subtotal, now, VoucherId, replacedOrderId);
                    var discount = quote.Discount;
                    var payable = subtotal - discount + (DeliveryType == "Delivery" ? OrderRules.DeliveryFee : 0m);
                    var redeemed = 0;
                    if (UsedPoints > 0)
                    {
                        if (customer == null || customer.loyalty_point < UsedPoints)
                            throw new InvalidOperationException("Tài khoản chưa có đủ điểm để quy đổi.");
                        redeemed = Math.Min(UsedPoints, (int)Math.Floor(payable / OrderRules.PointValue));
                        customer.loyalty_point -= redeemed;
                        payable -= redeemed * OrderRules.PointValue;
                    }

                    order = new Order
                    {
                        order_id = OrderRules.NewId("OD"), user_id = userId, customer_id = customerId,
                        warehouse_id = WarehouseStockService.GetMainWarehouseId(db),
                        bag_ingredient_id = OrderRules.GetOrderBagId(db),
                        source = "Online", delivery_type = DeliveryType, status = "Pending",
                        voucher_id = quote.Voucher?.voucher_id, discount_amount = discount + redeemed * OrderRules.PointValue,
                        total_amount = payable, redeemed_points = redeemed, created_at = now.LocalDateTime,
                        delivery_address = DeliveryType == "Delivery" ? Address : "Nhận tại cửa hàng",
                        note = ("Người nhận: " + FullName + " | SĐT: " + Phone + " | " + OrderNote).TrimEnd(' ', '|')
                    };
                    db.Orders.Add(order);
                    var details = OrderRules.AddLines(db, order.order_id, items);
                    OrderRules.RecordStatus(db, order, null, userId);
                    AddPayment(order, PaymentMethod, payable == 0m);
                    db.SaveChanges();
                    try
                    {
                        OrderRules.ReserveIngredients(db, order,
                            PaymentMethod == "VNPay" && payable > 0m ?
                                (DateTime?)DateTime.UtcNow.AddMinutes(OrderRules.VnPayHoldMinutes) : null, details);
                    }
                    catch (OrderRules.InsufficientStockException ex)
                    {
                        TempData["CartError"] = CheckoutStockMessage(ex, details, items);
                        return RedirectToAction("Index", "Cart");
                    }
                    transaction.Commit();
                }
                catch (InvalidOperationException ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                    return RedirectToAction("Checkout");
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    TempData["ErrorMessage"] = "Không thể tạo đơn hàng. Vui lòng thử lại.";
                    return RedirectToAction("Checkout");
                }
            }
            cancellationNotice?.QueueEmail();
            if (PaymentMethod == "VNPay" && order.total_amount > 0m)
            {
                cartService.TrackVnPayCheckout(order.order_id);
                return RedirectToAction("CreatePaymentUrl", "Payment", new { orderId = order.order_id });
            }

            cartService.ClearCart();
            NotificationService.NotifyNewOrder(order.order_id);
            return RedirectToAction("Tracking", new { id = order.order_id });
        }

        private static string CheckoutStockMessage(OrderRules.InsufficientStockException shortage,
            IReadOnlyList<OrderDetail> details, IReadOnlyList<CartItem> items)
        {
            var affected = new List<string>();
            for (var index = 0; index < details.Count; index++)
            {
                var detail = details[index];
                if (!shortage.DetailIds.Contains(detail.order_detail_id.Trim())) continue;

                var item = items[index];
                var toppings = new HashSet<string>(detail.OrderDetailToppings.Where(t =>
                    string.Equals(t.ingredient_id?.Trim(), shortage.IngredientId, StringComparison.OrdinalIgnoreCase))
                    .Select(t => t.topping_id.Trim()), StringComparer.OrdinalIgnoreCase);
                var description = $"{item.ProductName} ({item.SizeName})";
                if (toppings.Count > 0)
                    description += " · Topping: " + string.Join(", ", item.Toppings
                        .Where(t => toppings.Contains(t.ToppingId.Trim())).Select(t => t.ToppingName));
                affected.Add(description);
            }

            return shortage.Message + " Kiểm tra trong giỏ: " + string.Join(" · ", affected.Distinct()) +
                ". Bạn có thể đổi topping, bỏ món hoặc giảm số lượng rồi đặt lại.";
        }

        private Payment AddPayment(Order order, string method, bool paid)
        {
            var payment = new Payment
            {
                payment_id = OrderRules.NewId("PM"), order_id = order.order_id, amount = order.total_amount,
                payment_method = method, payment_status = paid ? "Paid" : "Pending",
                transaction_code = paid && order.source == "POS" ? "POS_" + order.order_id : null,
                paid_at = paid ? (DateTime?)DateTime.Now : null
            };
            db.Payments.Add(payment);
            return payment;
        }

        // =========================================================
        // GET: Order/History - Xem lịch sử tất cả đơn hàng của Khách
        // =========================================================
        public ActionResult History()
        {
            // 1. Kiểm tra đăng nhập
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 2. Lấy ID người dùng thực tế
            string currentUserId = Session["UserId"].ToString();

            // 3. Lấy danh sách các đơn hàng của khách này, sắp xếp mới nhất lên đầu

            var orders = OrderRules.OwnedOrders(db, currentUserId)
                           .OrderByDescending(o => o.created_at)
                           .ToList();

            var modelList = new List<OrderHistoryViewModel>();

            foreach (var o in orders)
            {
                // Tìm sản phẩm đầu tiên của đơn hàng này để làm hình đại diện
                var firstDetail = db.OrderDetails.FirstOrDefault(d => d.order_id == o.order_id);
                string imageUrl = "~/Assets/default.jpg";
                string productName = "Sản phẩm";
                int otherCount = 0;

                if (firstDetail != null)
                {
                    imageUrl = firstDetail.Product.image_url;
                    productName = firstDetail.Product.name;
                    // Đếm xem còn bao nhiêu món khác trong đơn
                    otherCount = db.OrderDetails.Count(d => d.order_id == o.order_id) - 1;
                }

                modelList.Add(new OrderHistoryViewModel
                {
                    OrderId = o.order_id,
                    CreatedAt = o.created_at,
                    TotalAmount = o.total_amount,
                    Status = o.status,
                    DeliveryType = o.delivery_type,
                    FirstProductImageUrl = imageUrl,
                    FirstProductName = productName,
                    OtherProductCount = otherCount
                });
            }

            return View(modelList);
        }

        // =========================================================
        // GET: Order/Details - Xem chi tiết hóa đơn
        // =========================================================
        public ActionResult Details(string id, bool fromTracking = false)
        {
            // Kiểm tra đăng nhập
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");

            bool isStaff = RequestAccess.IsStaff(Session);
            string listAction = isStaff ? "Index" : "History";
            if (string.IsNullOrEmpty(id)) return RedirectToAction(listAction);

            var orders = isStaff ? db.Orders.AsQueryable() : OrderRules.OwnedOrders(db, RequestAccess.UserId(Session));
            var order = orders.FirstOrDefault(o => o.order_id == id);
            if (order == null) return HttpNotFound();

            // Lấy thông tin thanh toán
            var payment = db.Payments.FirstOrDefault(p => p.order_id == id);

            // XỬ LÝ VIỆT HÓA PHƯƠNG THỨC THANH TOÁN
            string displayPaymentMethod = "Chưa rõ";
            if (payment != null)
            {
                if (payment.payment_method == "Cash") displayPaymentMethod = "Tiền mặt";
                else if (payment.payment_method == "Banking") displayPaymentMethod = "Chuyển khoản";
                else displayPaymentMethod = payment.payment_method;
            }

            // Lấy danh sách các món trong đơn
            var details = db.OrderDetails.Where(d => d.order_id == id).ToList();
            var itemsList = new List<OrderDetailItemViewModel>();

            foreach (var d in details)
            {
                var toppings = db.OrderDetailToppings
                                 .Where(t => t.order_detail_id == d.order_detail_id)
                                 .Select(t => t.Topping.name)
                                 .ToList();

                var sizeObj = db.ProductSizes.FirstOrDefault(s => s.size_id == d.size_id);
                string resolvedSizeName = sizeObj != null ? sizeObj.size_name : d.size_id;

                itemsList.Add(new OrderDetailItemViewModel
                {
                    ProductName = d.Product.name,
                    ImageUrl = d.Product.image_url,
                    SizeName = resolvedSizeName,
                    Quantity = d.quantity,
                    UnitPrice = d.unit_price_snapshot,
                    TotalPrice = d.total_price_snapshot,
                    Note = d.note,
                    ToppingNames = toppings
                });
            }

            // Lấy lịch sử trạng thái
            var histories = db.OrderStatusHistories
                              .Where(h => h.order_id == id)
                              .OrderByDescending(h => h.changed_at)
                              .ToList();

            string finalCustomerName = order.User != null ? order.User.full_name : (order.Customer != null ? order.Customer.full_name : "Khách vãng lai");
            string finalCustomerPhone = order.User != null ? order.User.phone : (order.Customer != null ? order.Customer.phone : "");

            var model = new OrderDetailViewModel
            {
                OrderId = order.order_id,
                CreatedAt = order.created_at,
                Status = order.status,
                TotalAmount = order.total_amount,
                DiscountAmount = order.discount_amount,
                DeliveryType = order.delivery_type,
                PaymentMethod = displayPaymentMethod,
                PaymentStatus = payment != null ? payment.payment_status : "Chưa thanh toán",
                PaidAt = payment?.paid_at,
                CanRecheckVnPay = !isStaff && order.status == "Pending" && payment?.payment_method == "VNPay" &&
                    (payment.payment_status == "Pending" || payment.payment_status == "Failed"),
                CustomerName = finalCustomerName,
                CustomerPhone = finalCustomerPhone,
                Items = itemsList,
                StatusHistories = histories,
                Address = order.delivery_address,
                Note = order.note,
            };

            ViewBag.BackUrl = fromTracking
                ? Url.Action("Tracking", new { id = order.order_id.Trim() })
                : Url.Action(listAction);
            return View(model);
        }

        // =========================================================
        // GET: Order/Tracking - Xem tiến trình giao hàng
        // =========================================================
        public ActionResult Tracking(string id)
        {
            if (string.IsNullOrEmpty(RequestAccess.UserId(Session))) return RedirectToAction("Login", "Account");
            if (string.IsNullOrEmpty(id)) return RedirectToAction("History");

            var orders = RequestAccess.IsStaff(Session) ? db.Orders.AsQueryable() : OrderRules.OwnedOrders(db, RequestAccess.UserId(Session));
            var order = orders.FirstOrDefault(o => o.order_id == id);
            if (order == null) return HttpNotFound();

            // Truyền mã đơn và trạng thái hiện tại ra View
            ViewBag.OrderId = order.order_id;
            ViewBag.Status = order.status;
            ViewBag.DeliveryType = order.delivery_type;
            var orderPayment = order.Payments.FirstOrDefault();
            ViewBag.PaymentAction = order.status == "Pending" && orderPayment?.payment_status != "Paid" &&
                (orderPayment?.payment_method == "Banking" || orderPayment?.payment_method == "VNPay")
                ? orderPayment.payment_method == "Banking" ? "Index" : "Result" : null;
            ViewBag.CanConfirmReceived = OrderRules.CanTransition(order, "Completed") &&
                order.Payments.Any(p => p.payment_status == "Paid" && p.amount == order.total_amount) &&
                OrderRules.OwnedOrders(db, RequestAccess.UserId(Session)).Any(o => o.order_id == order.order_id);
            // Lấy lịch sử để vẽ thanh Timeline
            var histories = db.OrderStatusHistories
                              .Where(h => h.order_id == id)
                              .OrderByDescending(h => h.changed_at)
                              .ToList();

            return View(histories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmReceived(string OrderId)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login", "Account");
            if (string.IsNullOrWhiteSpace(OrderId)) return HttpNotFound();

            OrderStatusNotice notice;
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                }
                catch (InvalidOperationException ex)
                {
                    TempData["TrackingError"] = ex.Message;
                    return RedirectToAction("Tracking", new { id = OrderId.Trim() });
                }
                var order = OrderRules.LockOrder(db, OrderId.Trim());
                if (order == null || !OrderRules.OwnedOrders(db, userId).Any(o => o.order_id == order.order_id))
                    return HttpNotFound();
                if (order.status == "Completed") return RedirectToAction("History");
                if (!OrderRules.CanTransition(order, "Completed"))
                    return new HttpStatusCodeResult(409, "Order is not ready for completion");

                var payment = db.Payments.FirstOrDefault(p => p.order_id == order.order_id);
                try
                {
                    OrderRules.Complete(db, order, payment, userId, allowCashSettlement: false);
                }
                catch (InvalidOperationException ex)
                {
                    TempData["TrackingError"] = ex.Message;
                    return RedirectToAction("Tracking", new { id = order.order_id.Trim() });
                }

                var previous = order.status;
                order.status = "Completed";
                notice = OrderRules.RecordStatus(db, order, previous, userId);
                db.SaveChanges();
                transaction.Commit();
            }
            notice?.QueueEmail();
            return RedirectToAction("History");
        }
        // =========================================================
        // GET: Order/POS - Màn hình Bán hàng tại quầy
        // =========================================================
        [HttpGet]
        public ActionResult POS()
        {
            // 1. Chỉ cho phép Nhân viên (R02) và Admin (R01) truy cập
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");
            string roleId = (Session["UserRole"]?.ToString() ?? "").Trim();
            if (roleId != "R01" && roleId != "R02") return RedirectToAction("History", "Order");

            // 2. Load danh sách danh mục, sản phẩm, toàn bộ size theo từng món, và topping
            ViewBag.Categories = db.Categories.Where(c => c.status == "Active").ToList();
            ViewBag.Products = db.Products.Where(p => p.status == "Available").ToList();

            // Mỗi size có giá bán riêng.
            ViewBag.Sizes = db.ProductSizes.Where(s => s.status == "Active").ToList();

            ViewBag.HasOrderBag = OrderRules.GetOrderBagId(db) != null;

            return View();
        }

        [HttpGet]
        public JsonResult PosAvailability(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId) || productId.Trim().Length > 10)
                return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            productId = productId.Trim();
            var sizes = db.ProductSizes.Where(s => s.product_id == productId && s.status == "Active" &&
                s.Product.status == "Available").ToList();
            var toppings = OrderRules.AllowedProductToppings(db, productId).OrderBy(t => t.name).ToList();
            var availableToppings = OrderRules.AvailableToppingIds(db, toppings);
            return Json(new
            {
                success = true,
                sizeIds = OrderRules.AvailableMenuSizes(db, sizes).Select(s => s.size_id.Trim()).ToArray(),
                toppings = toppings.Select(t => new
                {
                    id = t.topping_id.Trim(),
                    name = t.name,
                    price = t.price,
                    hasIngredient = OrderRules.HasToppingIngredient(t),
                    available = availableToppings.Contains(t.topping_id.Trim())
                }).ToArray()
            }, JsonRequestBehavior.AllowGet);
        }

        // =========================================================
        // POST: Order/CreatePosOrder - API Xử lý tính tiền bằng AJAX
        // =========================================================
        [HttpPost]
        public JsonResult CreatePosOrder(PosOrderRequest request)
        {
            if (!RequestAccess.IsStaff(Session) || string.IsNullOrEmpty(RequestAccess.UserId(Session)))
            {
                Response.StatusCode = 403;
                return Json(new { success = false, message = "Bạn không có quyền tạo đơn tại quầy." });
            }
            if (request?.CartItems == null || request.CartItems.Count == 0 || request.CartItems.Count > 100 ||
                request.CartItems.Any(i => i == null) || !ModelState.IsValid ||
                (request.PagerNumber.HasValue && (request.PagerNumber < 1 || request.PagerNumber > 50)) ||
                (request.PaymentMethod != "Cash" && request.PaymentMethod != "Banking"))
                return Json(new { success = false, message = "Giỏ hàng, số thẻ rung hoặc phương thức thanh toán không hợp lệ." });
            if (request.UsedPoints < 0)
                return Json(new { success = false, message = "Số điểm áp dụng không được nhỏ hơn 0." });

            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                    if (request.PagerNumber.HasValue && db.Orders.Any(o => o.pager_number == request.PagerNumber &&
                        (o.status == "Pending" || o.status == "Confirmed" || o.status == "Preparing" || o.status == "Ready")))
                        throw new InvalidOperationException("Thẻ rung đang được dùng cho đơn khác.");

                    var items = request.CartItems.Select(i => OrderRules.PriceItem(db, i.ProductId, i.SizeId,
                        i.ToppingIds, i.Quantity, i.Note)).ToList();
                    var subtotal = items.Sum(i => i.TotalPrice);
                    var phone = request.CustomerPhone?.Trim();
                    Customer customer = null;
                    if (!string.IsNullOrWhiteSpace(phone))
                    {
                        var customerId = db.Customers.Where(c => c.phone == phone).Select(c => c.customer_id).FirstOrDefault();
                        if (customerId == null) throw new InvalidOperationException("Số điện thoại chưa đăng ký thành viên.");
                        customer = OrderRules.LockCustomer(db, customerId);
                    }

                    var discount = request.UsedPoints * OrderRules.PointValue;
                    if (request.UsedPoints > 0 && (customer == null ||
                        customer.loyalty_point < request.UsedPoints || discount > subtotal))
                        throw new InvalidOperationException("Không đủ điểm hoặc số điểm vượt giá trị đơn hàng.");

                    var bagId = request.UseBag ? OrderRules.GetOrderBagId(db) : null;
                    if (request.UseBag && bagId == null)
                        throw new InvalidOperationException("Chưa cấu hình nguyên liệu túi đóng gói.");

                    var order = new Order
                    {
                        order_id = OrderRules.NewId("OD"), customer_id = customer?.customer_id, user_id = customer?.user_id,
                        warehouse_id = WarehouseStockService.GetMainWarehouseId(db),
                        bag_ingredient_id = bagId,
                        source = "POS", delivery_type = "Pickup", delivery_address = "Tại quầy",
                        status = request.PagerNumber.HasValue ? "Preparing" : "Completed",
                        total_amount = subtotal - discount, discount_amount = discount, redeemed_points = request.UsedPoints,
                        pager_number = request.PagerNumber, created_at = DateTime.Now
                    };

                    if (customer != null) customer.loyalty_point -= request.UsedPoints;

                    db.Orders.Add(order);
                    var details = OrderRules.AddLines(db, order.order_id, items);
                    var actor = RequestAccess.UserId(Session);
                    OrderRules.RecordStatus(db, order, null, actor);
                    var payment = AddPayment(order, request.PaymentMethod, paid: true);
                    if (order.status == "Completed")
                        OrderRules.Complete(db, order, payment, actor, allowCashSettlement: true, details: details);
                    else
                        OrderRules.ConsumeIngredientsOnce(db, order, actor, details);
                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, orderId = order.order_id, message = "Thanh toán thành công!" });
                }
                catch (InvalidOperationException ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    return Json(new { success = false, message = "Không thể lưu đơn. Vui lòng thử lại." });
                }
            }
        }
        // =========================================================
        // GET: Order/GetCustomerInfo - Dùng cho POS tra cứu điểm
        // =========================================================
        [HttpGet]
        public JsonResult GetCustomerInfo(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            string cleanPhone = phone.Trim();
            var customer = db.Customers.FirstOrDefault(c => c.phone != null && c.phone.Trim() == cleanPhone);

            if (customer != null)
            {
                return Json(new
                {
                    success = true,
                    name = customer.full_name,
                    points = customer.loyalty_point
                }, JsonRequestBehavior.AllowGet);
            }
            return Json(new { success = false }, JsonRequestBehavior.AllowGet);
        }

    }

}
