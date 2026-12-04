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
        internal const int VnPayHoldMinutes = 15;

        internal static string NewId(string prefix) =>
            prefix + Guid.NewGuid().ToString("N").Substring(0, 10 - prefix.Length).ToUpperInvariant();

        internal static bool IsDeliveryType(string value) => value == "Delivery" || value == "Pickup";
        internal static string GetOrderBagId(QUANLYBANTRASUAEntities db) =>
            db.Ingredients.Where(i => i.is_order_bag && i.status == "Active").Select(i => i.ingredient_id).SingleOrDefault();
        internal static bool IsOnlinePaymentMethod(string value) => value == "Cash" || value == "Banking" || value == "VNPay";

        internal static IQueryable<Order> OwnedOrders(QUANLYBANTRASUAEntities db, string userId) =>
            string.IsNullOrWhiteSpace(userId) ? db.Orders.Where(o => false) :
                db.Orders.Where(o => o.user_id == userId || (o.user_id == null && o.Customer.user_id == userId));

        internal static IQueryable<Order> SubmittedOrders(IQueryable<Order> orders) =>
            orders.Where(o => (o.status != "Pending" && o.status != "Cancelled") ||
                !o.Payments.Any(p => p.payment_method == "VNPay" &&
                    p.payment_status != "Paid" && p.payment_status != "Refunded"));

        internal static IQueryable<Voucher> ActiveManualVouchers(QUANLYBANTRASUAEntities db, DateTime now) =>
            db.Vouchers.Where(v => !v.is_birthday && v.status == "Active" && v.start_date <= now && v.end_date >= now);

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
            IEnumerable<string> toppingIds, int quantity, string note)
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

            var bagId = GetOrderBagId(db);
            var recipeLines = db.Recipes.Where(r => r.product_id == productId &&
                (bagId == null || r.ingredient_id != bagId)).ToList();
            if (!HasRecipeForSize(recipeLines, sizeId))
                throw new InvalidOperationException("Món chưa có công thức cho kích cỡ đã chọn nên tạm thời không thể đặt.");

            var ids = (toppingIds ?? Enumerable.Empty<string>()).Select(id => (id ?? "").Trim()).ToArray();
            if (ids.Length > 20 || ids.Any(string.IsNullOrEmpty) || ids.Distinct(StringComparer.OrdinalIgnoreCase).Count() != ids.Length)
                throw new InvalidOperationException("Topping không hợp lệ.");

            var toppings = new List<CartItemTopping>();
            if (ids.Length > 0)
            {
                var selected = AllowedProductToppings(db, productId).Where(t => ids.Contains(t.topping_id.Trim())).ToList();
                if (selected.Count != ids.Length)
                    throw new InvalidOperationException("Có topping không còn áp dụng cho món " + size.Product.name + ". Vui lòng chọn lại topping.");

                var unlinked = selected.FirstOrDefault(t => !HasToppingIngredient(t));
                if (unlinked != null)
                    throw new InvalidOperationException("Topping " + unlinked.name + " chưa được nối với nguyên liệu kho. Vui lòng chọn lại topping.");

                var availableIds = AvailableToppingIds(db, selected, quantity);
                var unavailable = selected.FirstOrDefault(t => !availableIds.Contains(t.topping_id.Trim()));
                if (unavailable != null)
                    throw new InvalidOperationException("Topping " + unavailable.name + " không đủ tồn cho số lượng đã chọn. Vui lòng chọn lại topping.");

                toppings = selected.Select(t => new CartItemTopping
                {
                    ToppingId = t.topping_id, ToppingName = t.name, Price = t.price
                }).ToList();
            }

            return new CartItem
            {
                ProductId = size.product_id, ProductName = size.Product.name, ImageUrl = size.Product.image_url,
                SizeId = size.size_id, SizeName = size.size_name,
                SizePrice = size.price_add, Quantity = quantity, Note = note?.Trim(), Toppings = toppings
            };
        }

        internal static decimal VoucherDiscount(Voucher voucher, decimal subtotal, DateTime now, string memberRank)
        {
            if (voucher == null || voucher.status?.Trim() != "Active" || voucher.start_date > now ||
                voucher.end_date < now || voucher.value <= 0 ||
                (voucher.type != "Fixed" && (voucher.type != "Percent" || voucher.value > 100)))
                throw new InvalidOperationException("Mã giảm giá đã hết hạn hoặc đơn hàng chưa đủ điều kiện.");
            if (!MembershipRules.MeetsMinimumRank(memberRank, voucher.minimum_rank))
                throw new InvalidOperationException(voucher.minimum_rank == "VIP"
                    ? "Voucher này chỉ dành cho thành viên VIP."
                    : "Voucher này yêu cầu hạng Gold trở lên.");
            if (subtotal < voucher.min_order_amount)
                throw new InvalidOperationException("Mã giảm giá đã hết hạn hoặc đơn hàng chưa đủ điều kiện.");
            var discount = voucher.type == "Percent" ? subtotal * voucher.value / 100m : voucher.value;
            return Math.Min(subtotal, Math.Round(discount, 0, MidpointRounding.AwayFromZero));
        }

        internal static (Voucher Voucher, decimal Discount) QuoteOnlineVoucher(QUANLYBANTRASUAEntities db,
            Customer customer, decimal subtotal, DateTimeOffset now, string voucherId = null, string replacedOrderId = null)
        {
            var localTime = now.LocalDateTime;
            var vietnamTime = now.ToOffset(TimeSpan.FromHours(7));
            var birthday = customer?.birthday;
            var isBirthday = birthday.HasValue && birthday.Value.Month == vietnamTime.Month &&
                birthday.Value.Day == vietnamTime.Day;

            if (!string.IsNullOrWhiteSpace(voucherId))
            {
                var voucher = db.Vouchers.Find(voucherId.Trim());
                if (voucher?.is_birthday == true && (!isBirthday ||
                    HasBirthdayOrder(db, customer.customer_id, vietnamTime, replacedOrderId)))
                    throw new InvalidOperationException("Ưu đãi sinh nhật chỉ áp dụng đúng ngày sinh và một lần mỗi năm.");

                return (voucher, VoucherDiscount(voucher, subtotal, localTime, MembershipRules.GetRank(db, customer)));
            }

            if (!isBirthday || subtotal <= 0m || HasBirthdayOrder(db, customer.customer_id, vietnamTime, replacedOrderId))
                return (null, 0m);

            var rank = MembershipRules.GetRank(db, customer);
            var candidates = db.Vouchers.Where(v => v.is_birthday && v.status == "Active" && v.start_date <= localTime &&
                v.end_date >= localTime && v.min_order_amount <= subtotal && v.value > 0 &&
                (v.type == "Fixed" || (v.type == "Percent" && v.value <= 100))).ToList();
            return candidates.Where(v => MembershipRules.MeetsMinimumRank(rank, v.minimum_rank))
                .Select(v => (Voucher: v, Discount: VoucherDiscount(v, subtotal, localTime, rank)))
                .Where(quote => quote.Discount > 0m)
                .OrderByDescending(quote => quote.Discount).ThenBy(quote => quote.Voucher.voucher_id)
                .FirstOrDefault();
        }

        private static bool HasBirthdayOrder(QUANLYBANTRASUAEntities db, string customerId, DateTimeOffset vietnamTime,
            string replacedOrderId)
        {
            var start = new DateTimeOffset(vietnamTime.Year, 1, 1, 0, 0, 0, vietnamTime.Offset);
            var from = start.LocalDateTime;
            var until = start.AddYears(1).LocalDateTime;
            var orders = db.Orders.Where(o => o.customer_id == customerId && o.Voucher.is_birthday &&
                o.status != "Cancelled" && o.created_at >= from && o.created_at < until);
            if (replacedOrderId != null) orders = orders.Where(o => o.order_id != replacedOrderId);
            return orders.Any();
        }

        internal static List<OrderDetail> AddLines(QUANLYBANTRASUAEntities db, string orderId, IReadOnlyCollection<CartItem> items)
        {
            var toppingIds = items.SelectMany(item => item.Toppings.Select(t => t.ToppingId.Trim())).Distinct().ToArray();
            var toppingConfigurations = db.Toppings.Where(t => toppingIds.Contains(t.topping_id.Trim()))
                .Select(t => new { t.topping_id, t.ingredient_id, t.ingredient_quantity, t.issue_warehouse_id })
                .ToList().ToDictionary(t => t.topping_id.Trim(), StringComparer.OrdinalIgnoreCase);

            var details = new List<OrderDetail>();
            foreach (var item in items)
            {
                string detailId = NewId("DT");
                var detail = new OrderDetail
                {
                    order_detail_id = detailId, order_id = orderId, product_id = item.ProductId, size_id = item.SizeId,
                    quantity = item.Quantity, unit_price_snapshot = item.SizePrice,
                    total_price_snapshot = item.TotalPrice, note = item.Note
                };
                db.OrderDetails.Add(detail);
                details.Add(detail);
                foreach (var topping in item.Toppings)
                {
                    if (!toppingConfigurations.TryGetValue(topping.ToppingId.Trim(), out var configuration))
                        throw new InvalidOperationException("Có topping không còn bán. Vui lòng chọn lại.");
                    db.OrderDetailToppings.Add(new OrderDetailTopping
                    {
                        id = NewId("TP"), order_detail_id = detailId, topping_id = topping.ToppingId,
                        OrderDetail = detail,
                        ingredient_id = configuration.ingredient_id, ingredient_quantity = configuration.ingredient_quantity,
                        issue_warehouse_id = configuration.issue_warehouse_id,
                        quantity = item.Quantity, price_snapshot = topping.Price
                    });
                }
            }
            return details;
        }

        internal static OrderStatusNotice RecordStatus(QUANLYBANTRASUAEntities db, Order order, string oldStatus, string actor)
        {
            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                history_id = NewId("HS"), order_id = order.order_id, old_status = oldStatus,
                new_status = order.status, changed_by = actor, changed_at = DateTime.Now
            });
            return OrderStatusNotice.Add(db, order, oldStatus);
        }

        // The caller holds the order lock for the duration of its transaction.
        internal static OrderStatusNotice CancelUnpaidVnPay(QUANLYBANTRASUAEntities db, Order order, Payment payment, string actor)
        {
            if (order.status != "Pending" || payment.payment_method != "VNPay" ||
                (payment.payment_status != "Pending" && payment.payment_status != "Failed")) return null;

            if (order.redeemed_points.GetValueOrDefault() > 0 && order.customer_id != null)
            {
                var customer = LockCustomer(db, order.customer_id);
                if (customer != null) customer.loyalty_point += order.redeemed_points.Value;
            }

            payment.payment_status = "Failed";
            order.status = "Cancelled";
            ReleaseStockReservation(db, order.order_id);
            return RecordStatus(db, order, "Pending", actor);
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

            ConsumeIngredientsOnce(db, order, actor, details);
        }

        internal static List<ProductSize> AvailableMenuSizes(QUANLYBANTRASUAEntities db, IReadOnlyCollection<ProductSize> sizes)
        {
            if (sizes.Count == 0) return new List<ProductSize>();

            var productIds = sizes.Select(s => s.product_id).Distinct().ToArray();
            var bagId = GetOrderBagId(db);
            var recipes = db.Recipes.Include(r => r.Ingredient)
                .Where(r => productIds.Contains(r.product_id) && (bagId == null || r.ingredient_id != bagId))
                .ToList().ToLookup(r => r.product_id.Trim(), StringComparer.OrdinalIgnoreCase);
            var mainWarehouseId = WarehouseStockService.GetMainWarehouseId(db);
            var stockLocations = WarehouseStockService.GetSellableStockLocations(db);

            return sizes.Where(size =>
            {
                var recipeLines = RecipeLinesForSize(recipes[size.product_id.Trim()], size.size_id.Trim()).ToList();
                return recipeLines.Count > 0 && recipeLines.All(lines =>
                {
                    var ingredient = lines[0].Ingredient;
                    if (ingredient?.status != "Active" || !HasRecipeUnits(lines)) return false;

                    var locations = stockLocations[ingredient.ingredient_id.Trim()];
                    return lines.GroupBy(r => WarehouseStockService.RecipeIssueWarehouseId(r, mainWarehouseId)).All(group =>
                    {
                        var quantity = group.Sum(r => r.quantity);
                        var balance = locations.FirstOrDefault(location => location.warehouse_id == group.Key)?.quantity_in_stock ?? 0m;
                        return quantity > 0 && balance >= quantity;
                    });
                });
            })
                .ToList();
        }

        internal static HashSet<string> ProductIdsWithRecipes(QUANLYBANTRASUAEntities db, IEnumerable<string> productIds)
        {
            var ids = (productIds ?? Enumerable.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (ids.Length == 0) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var sizes = db.ProductSizes.AsNoTracking()
                .Where(size => ids.Contains(size.product_id) && size.status == "Active").ToList();
            if (sizes.Count == 0) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var bagId = GetOrderBagId(db);
            var recipes = db.Recipes.Where(recipe => ids.Contains(recipe.product_id) &&
                (bagId == null || recipe.ingredient_id != bagId))
                .ToList().ToLookup(recipe => recipe.product_id.Trim(), StringComparer.OrdinalIgnoreCase);
            return new HashSet<string>(sizes.Where(size =>
                    HasRecipeForSize(recipes[size.product_id.Trim()], size.size_id.Trim()))
                .Select(size => size.product_id.Trim()), StringComparer.OrdinalIgnoreCase);
        }

        internal static IQueryable<Topping> AllowedProductToppings(QUANLYBANTRASUAEntities db, string productId) =>
            db.ProductToppings.Where(pt => pt.product_id == productId && pt.is_allowed && pt.Topping.status == "Active")
                .Select(pt => pt.Topping);

        internal static bool HasToppingIngredient(Topping topping) =>
            !string.IsNullOrWhiteSpace(topping.ingredient_id) && topping.ingredient_quantity.GetValueOrDefault() > 0;

        internal static HashSet<string> AvailableToppingIds(QUANLYBANTRASUAEntities db, IReadOnlyCollection<Topping> toppings,
            int servings = 1)
        {
            var configured = toppings.Where(HasToppingIngredient).ToList();
            if (configured.Count == 0) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var ingredientIds = configured.Select(t => t.ingredient_id).Distinct().ToArray();
            var ingredients = db.Ingredients.Where(i => ingredientIds.Contains(i.ingredient_id)).ToList()
                .ToDictionary(i => i.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);
            var stock = WarehouseStockService.GetSellableStockLocations(db);
            var mainWarehouseId = WarehouseStockService.GetMainWarehouseId(db);

            return new HashSet<string>(configured.Where(t =>
                {
                    var ingredientId = t.ingredient_id.Trim();
                    if (!ingredients.TryGetValue(ingredientId, out var ingredient) || ingredient.status != "Active") return false;

                    var warehouseId = t.issue_warehouse_id ?? ingredient.issue_warehouse_id ?? mainWarehouseId;
                    var available = stock[ingredientId].FirstOrDefault(row => row.warehouse_id == warehouseId)?.quantity_in_stock ?? 0m;
                    return available >= t.ingredient_quantity.Value * servings;
                })
                .Select(t => t.topping_id.Trim()), StringComparer.OrdinalIgnoreCase);
        }

        internal static void ReserveIngredients(QUANLYBANTRASUAEntities db, Order order, DateTime? expiresAtUtc = null,
            List<OrderDetail> details = null)
        {
            if (order.stock_consumed_at.HasValue) return;

            var reservations = ReadStockReservation(db, order.order_id);
            var movements = reservations.Count > 0 ? reservations : BuildStockMovements(db, order, details);
            CheckIngredientsAvailable(db, order.order_id, movements, DateTime.Today);

            var expiry = (object)expiresAtUtc ?? DBNull.Value;
            if (reservations.Count > 0)
            {
                db.Database.ExecuteSqlCommand("UPDATE dbo.OrderStockReservations SET expires_at_utc = @p1 WHERE order_id = @p0",
                    order.order_id, expiry);
                return;
            }

            foreach (var movement in movements)
            {
                db.Database.ExecuteSqlCommand(
                    "INSERT dbo.OrderStockReservations (transaction_id, order_id, order_detail_id, warehouse_id, ingredient_id, quantity, reason, expires_at_utc) " +
                    "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7)",
                    movement.transaction_id, order.order_id, movement.order_detail_id, movement.warehouse_id,
                    movement.ingredient_id, movement.quantity, movement.reason, expiry);
            }
        }

        internal static void ReleaseStockReservation(QUANLYBANTRASUAEntities db, string orderId)
        {
            db.Database.ExecuteSqlCommand("DELETE FROM dbo.OrderStockReservations WHERE order_id = @p0", orderId);
        }

        private static List<InventoryTransaction> ReadStockReservation(QUANLYBANTRASUAEntities db, string orderId)
        {
            var rows = db.Database.SqlQuery<StockReservation>(
                "SELECT transaction_id, order_detail_id, warehouse_id, ingredient_id, quantity, reason " +
                "FROM dbo.OrderStockReservations WHERE order_id = @p0", orderId).ToList();
            var ingredientIds = rows.Select(r => r.ingredient_id).Distinct().ToArray();
            var ingredients = db.Ingredients.Where(i => ingredientIds.Contains(i.ingredient_id)).ToList()
                .ToDictionary(i => i.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);
            return rows.Select(r => new InventoryTransaction
            {
                transaction_id = r.transaction_id, order_detail_id = r.order_detail_id, warehouse_id = r.warehouse_id,
                ingredient_id = r.ingredient_id, quantity = r.quantity, reason = r.reason,
                Ingredient = ingredients[r.ingredient_id.Trim()], type = "OUT"
            }).ToList();
        }

        private static void CheckIngredientsAvailable(QUANLYBANTRASUAEntities db, string orderId, List<InventoryTransaction> movements, DateTime today)
        {
            var inactive = movements.FirstOrDefault(m => m.Ingredient.status != "Active");
            if (inactive != null)
                throw new InvalidOperationException("Nguyên liệu đã ngừng sử dụng: " + inactive.Ingredient.name + ".");

            foreach (var warehouse in movements.GroupBy(m => m.warehouse_id))
            {
                var balances = WarehouseStockService.GetSellableStock(db, warehouse.Key, orderId, today);
                foreach (var ingredient in warehouse.GroupBy(m => m.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase))
                {
                    if (!balances.TryGetValue(ingredient.Key, out var quantity) || quantity < ingredient.Sum(m => m.quantity))
                        throw InsufficientStock(db, ingredient);
                }
            }
        }

        // The caller holds the order lock or is creating the order in the same transaction.
        internal static void ConsumeIngredientsOnce(QUANLYBANTRASUAEntities db, Order order, string actor, List<OrderDetail> details = null)
        {
            if (order.stock_consumed_at.HasValue) return;

            var reservations = ReadStockReservation(db, order.order_id);
            var movements = reservations.Count > 0 ? reservations : BuildStockMovements(db, order, details);
            var now = DateTime.Now;
            CheckIngredientsAvailable(db, order.order_id, movements, now.Date);
            foreach (var group in movements.GroupBy(m => new { m.warehouse_id, IngredientId = m.ingredient_id.Trim() })
                .OrderBy(g => g.Key.IngredientId, StringComparer.OrdinalIgnoreCase).ThenBy(g => g.Key.warehouse_id))
            {
                var movement = group.First();
                var updated = WarehouseStockService.TryDecreaseStock(db, movement.warehouse_id, group.Key.IngredientId, group.Sum(m => m.quantity));
                if (updated == null) throw InsufficientStock(db, group);
                WarehouseStockService.IssueLots(db, group, actor, now);
                if (updated.CrossedThreshold) NotificationService.AddLowStock(db, movement.Ingredient, updated.Remaining);
            }

            ReleaseStockReservation(db, order.order_id);
            order.stock_consumed_at = now;
        }

        private sealed class StockReservation
        {
            public string transaction_id { get; set; }
            public string order_detail_id { get; set; }
            public int warehouse_id { get; set; }
            public string ingredient_id { get; set; }
            public decimal quantity { get; set; }
            public string reason { get; set; }
        }

        private static InsufficientStockException InsufficientStock(QUANLYBANTRASUAEntities db, IEnumerable<InventoryTransaction> movements)
        {
            var movement = movements.First();
            var name = db.Warehouses.Where(w => w.id == movement.warehouse_id).Select(w => w.name).FirstOrDefault();
            return new InsufficientStockException($"{name ?? "Kho xuất"} không đủ nguyên liệu {movement.Ingredient.name} còn hạn và sẵn sàng để xuất.",
                movement.ingredient_id.Trim(), movements.Select(m => m.order_detail_id));
        }

        internal sealed class InsufficientStockException : InvalidOperationException
        {
            internal InsufficientStockException(string message, string ingredientId, IEnumerable<string> detailIds) : base(message)
            {
                IngredientId = ingredientId;
                DetailIds = new HashSet<string>(detailIds.Select(id => id.Trim()), StringComparer.OrdinalIgnoreCase);
            }

            internal string IngredientId { get; }
            internal HashSet<string> DetailIds { get; }
        }

        private static IEnumerable<List<Recipe>> RecipeLinesForSize(IEnumerable<Recipe> recipes, string sizeId)
        {
            var ingredients = recipes.Where(r => string.IsNullOrWhiteSpace(r.size_id) ||
                    string.Equals(r.size_id.Trim(), sizeId, StringComparison.OrdinalIgnoreCase))
                .GroupBy(r => r.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);

            foreach (var ingredient in ingredients)
            {
                var specific = ingredient.Where(r => !string.IsNullOrWhiteSpace(r.size_id)).ToList();
                yield return specific.Count > 0 ? specific : ingredient.ToList();
            }
        }

        internal static bool HasRecipeForSize(IEnumerable<Recipe> recipes, string sizeId) =>
            RecipeLinesForSize(recipes, sizeId).Any();

        private static bool HasRecipeUnits(List<Recipe> lines) => lines.All(r =>
            string.Equals(r.unit?.Trim(), lines[0].Ingredient.unit?.Trim(), StringComparison.OrdinalIgnoreCase));

        private static List<InventoryTransaction> BuildStockMovements(QUANLYBANTRASUAEntities db, Order order,
            List<OrderDetail> details)
        {
            details = details ?? db.OrderDetails.Include(d => d.OrderDetailToppings)
                .Where(d => d.order_id == order.order_id).ToList();
            var orderId = order.order_id.Trim();
            var bagId = order.bag_ingredient_id?.Trim();
            var productIds = details.Select(d => d.product_id).Distinct().ToArray();
            var recipes = db.Recipes.Include(r => r.Ingredient)
                .Where(r => productIds.Contains(r.product_id) && (bagId == null || r.ingredient_id != bagId))
                .ToList()
                .ToLookup(r => r.product_id.Trim(), StringComparer.OrdinalIgnoreCase);
            var toppingIngredientIds = details.SelectMany(d => d.OrderDetailToppings)
                .Where(t => t.ingredient_id != null)
                .Select(t => t.ingredient_id.Trim()).Distinct().ToArray();
            var toppingIngredients = db.Ingredients.Where(i => toppingIngredientIds.Contains(i.ingredient_id.Trim()))
                .ToList().ToDictionary(i => i.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);
            var movements = new List<InventoryTransaction>();

            foreach (var detail in details)
            {
                var sizeId = detail.size_id?.Trim();
                foreach (var lines in RecipeLinesForSize(recipes[detail.product_id.Trim()], sizeId))
                {
                    var stockItem = lines[0].Ingredient;
                    if (!HasRecipeUnits(lines))
                        throw new InvalidOperationException("Kiểm tra định lượng và đơn vị công thức của " + stockItem.name + ".");

                    foreach (var group in lines.GroupBy(r => WarehouseStockService.RecipeIssueWarehouseId(r, order.warehouse_id)))
                    {
                        var quantity = group.Sum(r => r.quantity) * detail.quantity;
                        if (quantity <= 0)
                            throw new InvalidOperationException("Kiểm tra định lượng công thức của " + stockItem.name + ".");

                        movements.Add(new InventoryTransaction
                        {
                            transaction_id = NewId("TX"), ingredient_id = stockItem.ingredient_id, order_detail_id = detail.order_detail_id,
                            warehouse_id = group.Key, quantity = quantity, type = "OUT",
                            reason = "Xuất nguyên liệu cho đơn " + orderId, Ingredient = stockItem
                        });
                    }
                }

                foreach (var topping in detail.OrderDetailToppings.Where(t => t.ingredient_id != null &&
                    !string.Equals(t.ingredient_id.Trim(), bagId, StringComparison.OrdinalIgnoreCase)))
                {
                    var stockItem = toppingIngredients[topping.ingredient_id.Trim()];
                    movements.Add(new InventoryTransaction
                    {
                        transaction_id = NewId("TX"), ingredient_id = stockItem.ingredient_id, order_detail_id = detail.order_detail_id,
                        warehouse_id = topping.issue_warehouse_id ?? stockItem.issue_warehouse_id ?? order.warehouse_id,
                        quantity = topping.ingredient_quantity.Value * topping.quantity,
                        type = "OUT", Ingredient = stockItem,
                        reason = "Xuất nguyên liệu cho topping " + topping.topping_id.Trim() + " của đơn " + orderId
                    });
                }
            }

            if (!string.IsNullOrWhiteSpace(bagId))
            {
                var bag = db.Ingredients.Find(bagId);
                var firstLine = details.OrderBy(d => d.order_detail_id, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                if (bag == null || firstLine == null)
                    throw new InvalidOperationException("Không tìm thấy túi đóng gói hoặc dòng hàng của đơn.");

                movements.Add(new InventoryTransaction
                {
                    transaction_id = NewId("TX"), ingredient_id = bag.ingredient_id, order_detail_id = firstLine.order_detail_id,
                    warehouse_id = bag.issue_warehouse_id ?? order.warehouse_id,
                    quantity = 1m, type = "OUT",
                    reason = "Xuất 1 túi đóng gói cho đơn " + orderId, Ingredient = bag
                });
            }

            return movements;
        }

    }
}
