using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace DoAnLapTrinhWeb.Services
{
    internal static class OrderRules
    {
        internal const decimal DeliveryFee = 15000m;
        internal const decimal PointValue = 1000m;

        internal static string NewId(string prefix) =>
            prefix + Guid.NewGuid().ToString("N").Substring(0, 10 - prefix.Length).ToUpperInvariant();

        internal static bool IsDeliveryType(string value) => value == "Delivery" || value == "Pickup";
        internal static bool IsOnlinePaymentMethod(string value) => value == "Cash" || value == "Banking" || value == "VNPay";

        internal static IQueryable<Order> OwnedOrders(QUANLYBANTRASUAEntities db, string userId) =>
            string.IsNullOrWhiteSpace(userId) ? db.Orders.Where(o => false) :
                db.Orders.Where(o => o.user_id == userId || (o.user_id == null && o.Customer.user_id == userId));

        internal static IQueryable<Order> SubmittedOrders(IQueryable<Order> orders) =>
            orders.Where(o => (o.status != "Pending" && o.status != "Cancelled") ||
                !o.Payments.Any(p => p.payment_method == "VNPay" &&
                    p.payment_status != "Paid" && p.payment_status != "Refunded"));

        internal static Order LockOrder(QUANLYBANTRASUAEntities db, string orderId) =>
            db.Orders.SqlQuery("SELECT * FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK) WHERE order_id = @p0", orderId)
                .SingleOrDefault();

        internal static Customer LockCustomer(QUANLYBANTRASUAEntities db, string customerId) =>
            db.Customers.SqlQuery("SELECT * FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE customer_id = @p0", customerId)
                .SingleOrDefault();

        internal static Product LockProduct(QUANLYBANTRASUAEntities db, string productId) =>
            db.Products.SqlQuery("SELECT * FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE product_id = @p0", productId)
                .SingleOrDefault();

        internal static bool ValidPrice(decimal value) =>
            value >= 0m && value <= 9999999999.99m && decimal.Round(value, 2) == value;

        internal static CartItem PriceItem(QUANLYBANTRASUAEntities db, string productId, string sizeId,
            IEnumerable<string> toppingIds, int quantity, string note, bool atCounter = false)
        {
            if (string.IsNullOrWhiteSpace(productId) || string.IsNullOrWhiteSpace(sizeId) || quantity < 1 || quantity > 99 ||
                (note?.Length ?? 0) > 250)
                throw new InvalidOperationException("Món, kích cỡ, số lượng hoặc ghi chú không hợp lệ.");

            productId = productId.Trim();
            sizeId = sizeId.Trim();
            var size = db.ProductSizes.Include(s => s.Product).FirstOrDefault(s => s.size_id == sizeId && s.product_id == productId &&
                s.status == "Active" && s.Product.status == "Available");
            if (size == null)
                throw new InvalidOperationException("Món hoặc kích cỡ đã ngừng bán. Vui lòng chọn lại.");

            var ids = (toppingIds ?? Enumerable.Empty<string>()).Select(id => (id ?? "").Trim()).ToArray();
            if (ids.Length > 20 || ids.Any(string.IsNullOrEmpty) || ids.Distinct(StringComparer.OrdinalIgnoreCase).Count() != ids.Length)
                throw new InvalidOperationException("Topping không hợp lệ.");

            var toppings = new List<CartItemTopping>();
            if (ids.Length > 0)
            {
                var available = db.Toppings.Where(t => ids.Contains(t.topping_id.Trim()) && t.status == "Active");
                if (!atCounter)
                    available = available.Where(t => db.ProductToppings.Any(pt => pt.product_id == productId &&
                        pt.topping_id == t.topping_id && pt.is_allowed));
                toppings = available.Select(t => new CartItemTopping
                {
                    ToppingId = t.topping_id, ToppingName = t.name, Price = t.price
                }).ToList();
                if (toppings.Count != ids.Length)
                    throw new InvalidOperationException("Có topping không còn áp dụng cho món đã chọn.");
            }

            return new CartItem
            {
                ProductId = size.product_id, ProductName = size.Product.name, ImageUrl = size.Product.image_url,
                BasePrice = size.Product.base_price, SizeId = size.size_id, SizeName = size.size_name,
                SizePrice = size.price_add, Quantity = quantity, Note = note?.Trim(), Toppings = toppings
            };
        }

        internal static decimal VoucherDiscount(Voucher voucher, decimal subtotal, DateTime now)
        {
            if (voucher == null || voucher.status?.Trim() != "Active" || voucher.start_date > now ||
                voucher.end_date < now || subtotal < voucher.min_order_amount || voucher.value <= 0 ||
                (voucher.type != "Fixed" && (voucher.type != "Percent" || voucher.value > 100)))
                throw new InvalidOperationException("Mã giảm giá đã hết hạn hoặc đơn hàng chưa đủ điều kiện.");
            var discount = voucher.type == "Percent" ? subtotal * voucher.value / 100m : voucher.value;
            return Math.Min(subtotal, Math.Round(discount, 0, MidpointRounding.AwayFromZero));
        }

        internal static List<OrderDetail> AddLines(QUANLYBANTRASUAEntities db, string orderId, IEnumerable<CartItem> items)
        {
            var details = new List<OrderDetail>();
            foreach (var item in items)
            {
                string detailId = NewId("DT");
                var detail = new OrderDetail
                {
                    order_detail_id = detailId, order_id = orderId, product_id = item.ProductId, size_id = item.SizeId,
                    quantity = item.Quantity, unit_price_snapshot = item.BasePrice + item.SizePrice,
                    total_price_snapshot = item.TotalPrice, note = item.Note
                };
                db.OrderDetails.Add(detail);
                details.Add(detail);
                foreach (var topping in item.Toppings)
                {
                    db.OrderDetailToppings.Add(new OrderDetailTopping
                    {
                        id = NewId("TP"), order_detail_id = detailId, topping_id = topping.ToppingId,
                        quantity = item.Quantity, price_snapshot = topping.Price
                    });
                }
            }
            return details;
        }

        internal static void RecordStatus(QUANLYBANTRASUAEntities db, Order order, string oldStatus, string actor)
        {
            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                history_id = NewId("HS"), order_id = order.order_id, old_status = oldStatus,
                new_status = order.status, changed_by = actor, changed_at = DateTime.Now
            });
        }

        // The caller holds the order lock for the duration of its transaction.
        internal static void CancelUnpaidVnPay(QUANLYBANTRASUAEntities db, Order order, Payment payment, string actor)
        {
            if (order.status != "Pending" || payment.payment_method != "VNPay" ||
                (payment.payment_status != "Pending" && payment.payment_status != "Failed")) return;

            if (order.redeemed_points.GetValueOrDefault() > 0 && order.customer_id != null)
            {
                var customer = LockCustomer(db, order.customer_id);
                if (customer != null) customer.loyalty_point += order.redeemed_points.Value;
            }

            payment.payment_status = "Failed";
            order.status = "Cancelled";
            RecordStatus(db, order, "Pending", actor);
        }

        internal static bool CanTransition(Order order, string next)
        {
            bool delivery = order.delivery_type == "Delivery";
            switch (order.status?.Trim())
            {
                case "Pending": return next == "Confirmed" || next == "Cancelled";
                case "Confirmed": return next == "Preparing" || next == "Cancelled";
                case "Preparing": return next == (delivery ? "Delivering" : "Ready") || next == "Cancelled";
                case "Delivering": return delivery && next == "Completed";
                case "Ready": return !delivery && next == "Completed";
                default: return false;
            }
        }

        internal static void Complete(QUANLYBANTRASUAEntities db, Order order, Payment payment, string actor,
            bool allowCashSettlement, List<OrderDetail> details = null)
        {
            if (payment == null || payment.amount != order.total_amount)
                throw new InvalidOperationException("Chưa có thanh toán khớp với đơn hàng.");
            if (payment.payment_status != "Paid")
            {
                if (!allowCashSettlement || payment.payment_method != "Cash" || payment.payment_status != "Pending")
                    throw new InvalidOperationException("Đơn hàng đang chờ xác nhận thanh toán.");
                payment.payment_status = "Paid";
                payment.paid_at = DateTime.Now;
            }

            var customerId = order.customer_id ?? db.Customers.Where(c => c.user_id == order.user_id && order.user_id != null)
                .Select(c => c.customer_id).FirstOrDefault();
            var customer = customerId == null ? null : LockCustomer(db, customerId);
            if (customer != null)
            {
                order.customer_id = customer.customer_id;
                var points = (int)(order.total_amount / 10000m);
                customer.loyalty_point += points;
                if (points > 0)
                    NotificationService.Add(db, customer.user_id, "Bạn vừa nhận điểm thưởng",
                        $"Đơn #{order.order_id.Trim()} đã cộng {points} điểm vào tài khoản của bạn.",
                        NotificationService.OrderStatusType, order.order_id.Trim(), "Order");
            }

            details = details ?? db.OrderDetails.Where(d => d.order_id == order.order_id).ToList();
            ConsumeIngredients(db, order.order_id, details, actor);
        }

        private static void ConsumeIngredients(QUANLYBANTRASUAEntities db, string orderId, List<OrderDetail> details, string actor)
        {
            var productIds = details.Select(d => d.product_id).Distinct().ToArray();
            var recipes = db.Recipes.Include(r => r.Ingredient)
                .Where(r => productIds.Contains(r.product_id))
                .ToList()
                .ToLookup(r => r.product_id.Trim(), StringComparer.OrdinalIgnoreCase);
            var movements = new List<InventoryTransaction>();
            var now = DateTime.Now;

            foreach (var detail in details)
            {
                var sizeId = detail.size_id?.Trim();
                var ingredients = recipes[detail.product_id.Trim()]
                    .Where(r => string.IsNullOrWhiteSpace(r.size_id) ||
                        string.Equals(r.size_id.Trim(), sizeId, StringComparison.OrdinalIgnoreCase))
                    .GroupBy(r => r.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);

                foreach (var ingredient in ingredients)
                {
                    var specific = ingredient.Where(r => !string.IsNullOrWhiteSpace(r.size_id)).ToList();
                    var lines = specific.Count > 0 ? specific : ingredient.ToList();
                    var stockItem = lines[0].Ingredient;
                    var quantity = lines.Sum(r => r.quantity) * detail.quantity;
                    if (quantity <= 0 || lines.Any(r => !string.Equals(r.unit?.Trim(), stockItem.unit?.Trim(), StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidOperationException("Kiểm tra định lượng và đơn vị công thức của " + stockItem.name + ".");

                    movements.Add(new InventoryTransaction
                    {
                        transaction_id = NewId("TX"), ingredient_id = stockItem.ingredient_id, order_detail_id = detail.order_detail_id,
                        quantity = quantity, type = "OUT", created_at = now, created_by = actor,
                        reason = "Xuất nguyên liệu cho đơn " + orderId.Trim(), Ingredient = stockItem
                    });
                }
            }

            foreach (var group in movements.GroupBy(m => m.ingredient_id).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            {
                var quantity = group.Sum(m => m.quantity);
                var updated = db.Database.SqlQuery<StockDeduction>(
                    "UPDATE dbo.Ingredients SET quantity_in_stock = quantity_in_stock - @p0 " +
                    "OUTPUT inserted.quantity_in_stock AS Remaining, " +
                    "CAST(CASE WHEN deleted.quantity_in_stock > inserted.min_threshold AND " +
                    "inserted.quantity_in_stock <= inserted.min_threshold THEN 1 ELSE 0 END AS bit) AS CrossedThreshold " +
                    "WHERE ingredient_id = @p1 AND status = 'Active' AND quantity_in_stock >= @p0", quantity, group.Key).SingleOrDefault();
                var ingredient = group.First().Ingredient;
                if (updated == null)
                    throw new InvalidOperationException("Tồn kho không đủ hoặc nguyên liệu đã ngừng dùng: " + ingredient.name + ".");
                if (updated.CrossedThreshold) NotificationService.AddLowStock(db, ingredient, updated.Remaining);
            }

            db.InventoryTransactions.AddRange(movements);
        }

        private sealed class StockDeduction
        {
            public decimal Remaining { get; set; }
            public bool CrossedThreshold { get; set; }
        }
    }
}
