using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DoAnLapTrinhWeb.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DoAnLapTrinhWeb.Services
{
    public class TraSuaToolService : IDisposable
    {
        // Khởi tạo DbContext từ EDMX
        private readonly QUANLYBANTRASUAEntities _db = new QUANLYBANTRASUAEntities();

        public TraSuaToolService() => _db.Database.CommandTimeout = 8;

        internal JObject ListMenu(string query = null, decimal? maxPrice = null, string sort = null, int limit = 30, int offset = 0)
        {
            try
            {
                var products = _db.Products.AsNoTracking()
                    .Where(p => p.status == "Available" && p.Category.status == "Active")
                    .OrderBy(p => p.Category.category_name).ThenBy(p => p.name).ThenBy(p => p.product_id)
                    .Select(p => new { p.product_id, p.name, p.description, Category = p.Category.category_name })
                    .ToList();

                var keywords = NormalizeChatText(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (keywords.Length > 0)
                    products = products.Where(p =>
                    {
                        var text = " " + NormalizeChatText(p.name + " " + p.Category + " " + p.description) + " ";
                        return keywords.All(word => text.Contains(" " + word + " "));
                    }).ToList();

                if (products.Count == 0) return new JObject { ["items"] = new JArray() };

                var productIds = products.Select(p => p.product_id).ToArray();
                var sizes = _db.ProductSizes.AsNoTracking()
                    .Where(s => s.status == "Active" && productIds.Contains(s.product_id)).ToList();
                var sellableSizes = OrderRules.AvailableMenuSizes(_db, sizes);
                var lowestPriceAdd = sellableSizes.GroupBy(s => s.product_id.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.Min(s => s.price_add), StringComparer.OrdinalIgnoreCase);

                var menu = products.Select(product => new
                {
                    TenMon = product.name,
                    NhomMon = product.Category,
                    MoTa = product.description?.Length > 200 ? product.description.Substring(0, 200) : product.description,
                    GiaTu = lowestPriceAdd.TryGetValue(product.product_id.Trim(), out var priceAdd)
                        ? (decimal?)priceAdd : null
                });
                if (maxPrice.HasValue) menu = menu.Where(item => item.GiaTu <= maxPrice);
                if (sort == "price_highest") menu = menu.Where(item => item.GiaTu.HasValue).OrderByDescending(item => item.GiaTu);
                if (sort == "price_lowest") menu = menu.Where(item => item.GiaTu.HasValue).OrderBy(item => item.GiaTu);
                var results = menu.ToList();
                return new JObject
                {
                    ["total"] = results.Count,
                    ["price_basis"] = "Giá của size còn hàng rẻ nhất của từng món. Giá null nghĩa là tạm hết hàng.",
                    ["items"] = JArray.FromObject(results.Skip(Math.Max(0, offset)).Take(Math.Max(1, Math.Min(50, limit))))
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Could not load the chatbot menu ({0}).", ex.GetType().Name);
                return new JObject { ["error"] = "Hiện em chưa đọc được thực đơn. Bạn thử lại sau nhé." };
            }
        }

        internal JObject ListBestSellers()
        {
            var since = DateTime.Now.AddDays(-30);
            var items = _db.OrderDetails.AsNoTracking().Where(d => d.Order.created_at >= since && d.Order.status == "Completed" &&
                    d.Product.status == "Available" && d.Product.Category.status == "Active")
                .GroupBy(d => new { d.product_id, d.Product.name })
                .Select(g => new { name = g.Key.name, quantity = g.Sum(d => d.quantity) })
                .OrderByDescending(item => item.quantity).ThenBy(item => item.name).Take(5).Select(item => item.name).ToList();
            return new JObject { ["days"] = 30, ["items"] = JArray.FromObject(items) };
        }

        internal JObject ListPromotions(string userId)
        {
            var rank = MembershipRules.GetAccountRank(_db, userId);
            var vouchers = OrderRules.ActiveManualVouchers(_db, DateTime.Now).OrderBy(v => v.end_date).ThenBy(v => v.code)
                .Select(v => new { code = v.code, type = v.type, value = v.value, minimumOrder = v.min_order_amount,
                    minimumRank = v.minimum_rank, expiresAt = v.end_date }).ToList()
                .Where(v => MembershipRules.MeetsMinimumRank(rank, v.minimumRank)).Take(30);
            return new JObject { ["items"] = JArray.FromObject(vouchers) };
        }

        internal JObject GetOrders(string userId, string orderId)
        {
            if (string.IsNullOrEmpty(userId)) return new JObject { ["message"] = "Bạn cần đăng nhập tài khoản khách hàng để xem đơn." };
            var orders = OrderRules.OwnedOrders(_db, userId).AsNoTracking();
            if (!string.IsNullOrWhiteSpace(orderId))
            {
                var id = orderId.Trim();
                orders = orders.Where(o => o.order_id == id);
            }
            var results = orders.OrderByDescending(o => o.created_at).Take(10).Select(o => new
            {
                code = o.order_id, placedAt = o.created_at, total = o.total_amount, status = o.status,
                items = o.OrderDetails.Select(d => new { name = d.Product.name, quantity = d.quantity })
            }).ToList();
            if (results.Count == 0 && !string.IsNullOrWhiteSpace(orderId))
                return new JObject { ["message"] = "Không tìm thấy đơn này trong tài khoản của bạn." };
            return new JObject { ["items"] = JArray.FromObject(results) };
        }

        public void Dispose() => _db.Dispose();

        // 1. Tìm theo gu vị
        internal JObject SearchMenuByFlavor(string flavorQuery) => string.IsNullOrWhiteSpace(flavorQuery)
            ? new JObject { ["message"] = "Bạn thích đồ uống có vị nào?" }
            : ListMenu(flavorQuery, sort: "price_lowest", limit: 4);

        internal JObject RecommendRefreshingDrinks()
        {
            try
            {
                var sizes = _db.ProductSizes.AsNoTracking().Include(s => s.Product.Category)
                    .Where(s => s.status == "Active" && s.Product.status == "Available" && s.Product.Category.status == "Active" &&
                        (s.Product.Category.category_name.Contains("trái cây") || s.Product.Category.category_name.Contains("hoa quả") ||
                            s.Product.description.Contains("thanh mát") || s.Product.description.Contains("giải khát") ||
                            s.Product.description.Contains("thanh nhiệt")))
                    .ToList();

                if (sizes.Count == 0) return new JObject { ["message"] = "Hiện chưa có món thanh mát đang bán." };

                var recommendations = OrderRules.AvailableMenuSizes(_db, sizes)
                    .GroupBy(s => s.product_id)
                    .Select(group =>
                    {
                        var product = group.First().Product;
                        var category = product.Category.category_name;
                        return new
                        {
                            TenMon = product.name,
                            NhomMon = category,
                            MoTa = product.description,
                            GiaTu = group.Min(s => s.price_add),
                            LaDoUongTraiCay = category.IndexOf("trái cây", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                category.IndexOf("hoa quả", StringComparison.OrdinalIgnoreCase) >= 0
                        };
                    })
                    .OrderByDescending(drink => drink.LaDoUongTraiCay)
                    .ThenBy(drink => drink.GiaTu)
                    .ThenBy(drink => drink.TenMon)
                    .Take(3)
                    .ToList();

                return recommendations.Count == 0
                    ? new JObject { ["message"] = "Các món thanh mát hiện chưa có sẵn. Có thể mời khách xem thực đơn hoặc hỏi thêm khẩu vị." }
                    : new JObject { ["drinks"] = JArray.FromObject(recommendations) };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Could not load refreshing drinks ({0}).", ex.GetType().Name);
                return new JObject { ["error"] = "Hiện chưa kiểm tra được các món thanh mát trong thực đơn." };
            }
        }

        // 2. Tra cứu giá và tình trạng còn hàng
        internal JObject CheckPriceAndStock(string itemName)
        {
            try
            {
                var key = NormalizeChatText(itemName).Trim(' ', '?', '.', '!');
                if (key.Length < 2) return new JObject { ["message"] = "Bạn muốn tra món hoặc topping nào?" };

                var products = _db.Products.AsNoTracking().Where(p => p.status == "Available" && p.Category.status == "Active")
                    .Select(p => new { Id = p.product_id, Name = p.name, Price = 0m, IsTopping = false }).ToList();
                var toppings = _db.Toppings.AsNoTracking().Where(t => t.status == "Active")
                    .Select(t => new { Id = t.topping_id, Name = t.name, Price = t.price, IsTopping = true }).ToList();
                var matches = products.Concat(toppings).Where(item => (" " + NormalizeChatText(item.Name) + " ")
                    .Contains(" " + key + " ")).ToList();
                var exact = matches.Where(item => NormalizeChatText(item.Name) == key).ToList();
                if (exact.Count != 0) matches = exact;

                if (matches.Count == 0)
                    return new JObject { ["message"] = "Em chưa tìm thấy món hoặc topping bạn hỏi. Bạn thử ghi rõ tên món nhé." };
                if (matches.Count > 1)
                {
                    var names = matches.Select(item => item.Name).OrderBy(name => name).Take(5);
                    return new JObject { ["message"] = "Có vài món khớp tên. Bạn muốn hỏi " + string.Join(", ", names) + "?" };
                }

                var match = matches[0];
                if (match.IsTopping)
                {
                    var topping = _db.Toppings.AsNoTracking().Single(t => t.topping_id == match.Id);
                    return new JObject
                    {
                        ["name"] = match.Name,
                        ["available"] = OrderRules.AvailableToppingIds(_db, new[] { topping }).Contains(topping.topping_id.Trim()),
                        ["price"] = match.Price
                    };
                }

                var sizes = _db.ProductSizes.AsNoTracking().Where(s => s.status == "Active" && s.product_id == match.Id).ToList();
                var sellable = new HashSet<string>(OrderRules.AvailableMenuSizes(_db, sizes).Select(s => s.size_id));
                return new JObject
                {
                    ["name"] = match.Name,
                    ["available"] = sellable.Count != 0,
                    ["sizes"] = JArray.FromObject(sizes.OrderBy(s => s.price_add).ThenBy(s => s.size_name).Select(size => new
                    {
                        name = size.size_name,
                        price = size.price_add,
                        available = sellable.Contains(size.size_id)
                    }))
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Could not look up an item in chat ({0}).", ex.GetType().Name);
                return new JObject { ["message"] = "Hiện em chưa kiểm tra được giá hoặc tình trạng của món. Bạn thử lại sau nhé." };
            }
        }

        internal static string NormalizeChatText(string text)
        {
            var lower = (text ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var normalized = new string(lower.Where(character => CharUnicodeInfo.GetUnicodeCategory(character) !=
                UnicodeCategory.NonSpacingMark).ToArray()).Replace('đ', 'd');
            return Regex.Replace(normalized, @"\s+", " ");
        }

        // 3. Tra cứu đơn hàng
        public string CheckOrderStatus(string orderId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(orderId)) return "Chưa nhập mã đơn.";
                var id = orderId.Trim();
                var ord = OrderRules.OwnedOrders(_db, userId).FirstOrDefault(o => o.order_id == id);
                if (ord == null)
                {
                    return $"Không tìm thấy đơn hàng mã '{orderId}'.";
                }

                return JsonConvert.SerializeObject(new
                {
                    MaDon = ord.order_id,
                    TongTien = ord.total_amount,
                    TrangThai = ord.status
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Could not look up an order ({0}).", ex.GetType().Name);
                return "Tạm thời chưa tra được đơn hàng.";
            }
        }
    }
}
