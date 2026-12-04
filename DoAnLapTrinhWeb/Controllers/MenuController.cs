using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class MenuController : Controller
    {
        private readonly QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        private string CurrentUserId => Session["UserId"]?.ToString().Trim();

        // GET: Menu
        public ActionResult Index(string productId = null)
        {
            
            ViewBag.Categories = db.Categories
                                   .Where(c => c.status == "Active")
                                   .ToList();

            var userId = CurrentUserId;
            if (RequestAccess.IsCustomer(Session) && !string.IsNullOrEmpty(userId))
            {
                var ids = db.Favorites.Where(f => f.UserId == userId)
                    .Select(f => f.ProductId).ToList();
                ViewBag.FavoriteIds = new HashSet<string>(ids.Select(id => id.Trim()), StringComparer.OrdinalIgnoreCase);
            }

            var products = db.Products.Where(p => p.Category.status == "Active").ToList();
            var productIdsWithRecipes = OrderRules.ProductIdsWithRecipes(db, products.Select(p => p.product_id));
            products = products.Where(p => productIdsWithRecipes.Contains(p.product_id.Trim())).ToList();
            var requestedProductId = productId?.Trim();
            ViewBag.OpenProductId = string.IsNullOrEmpty(requestedProductId) ? null :
                products.Where(p => p.status == "Available" && p.product_id.Trim() == requestedProductId)
                    .Select(p => p.product_id.Trim()).FirstOrDefault();
            ViewBag.PublicVouchers = OrderRules.ActiveManualVouchers(db, DateTime.Now)
                .Where(v => v.minimum_rank == "Standard").OrderBy(v => v.end_date).ThenBy(v => v.code).ToList();
            ViewBag.MenuPrices = InStockMenuPrices(products);
            return View(products);
        }

        [HttpGet]
        public ActionResult Favorites()
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Favorites", "Menu") });
            }

            var products = db.Favorites.AsNoTracking()
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id)
                .Select(f => f.Product)
                .Include(p => p.Category)
                .ToList();
            var productIdsWithRecipes = OrderRules.ProductIdsWithRecipes(db, products.Select(p => p.product_id));
            products = products.Where(p => productIdsWithRecipes.Contains(p.product_id.Trim())).ToList();

            ViewBag.ShowFavorites = true;
            ViewBag.MenuPrices = InStockMenuPrices(products);
            return View("Index", products);
        }

        private Dictionary<string, decimal> InStockMenuPrices(IEnumerable<Product> products)
        {
            var productIds = products.Where(p => p.status == "Available").Select(p => p.product_id).ToArray();
            var sizes = db.ProductSizes.AsNoTracking().Where(s => productIds.Contains(s.product_id) && s.status == "Active").ToList();
            return OrderRules.AvailableMenuSizes(db, sizes)
                .GroupBy(s => s.product_id.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Min(s => s.price_add), StringComparer.OrdinalIgnoreCase);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetFavorite(string productId, bool? favorite)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
            {
                return new HttpStatusCodeResult(401);
            }

            productId = productId?.Trim();
            if (string.IsNullOrEmpty(productId) || productId.Length > 10 || !favorite.HasValue)
            {
                return new HttpStatusCodeResult(400);
            }

            var favorites = db.Favorites.Where(f => f.UserId == userId && f.ProductId == productId);
            var existing = favorites.SingleOrDefault();
            if (favorite.Value == (existing != null))
            {
                return Json(new { favorite = favorite.Value });
            }

            if (favorite.Value)
            {
                var product = db.Products.FirstOrDefault(p => p.product_id == productId && p.Category.status == "Active");
                if (product == null)
                {
                    return HttpNotFound();
                }

                db.Favorites.Add(new Favorite
                {
                    UserId = userId,
                    ProductId = product.product_id.Trim(),
                    CreatedAt = DateTime.Now
                });
            }
            else
            {
                db.Favorites.Remove(existing);
            }

            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Another request may already have applied the same change.
                if (favorites.Any() != favorite.Value)
                {
                    throw;
                }
            }

            return Json(new { favorite = favorite.Value });
        }

        // GET: Menu/GetProductDetails?id={product_id}
        // Hàm này vẫn giữ nguyên để gọi AJAX cho Modal
        [HttpGet]
        public JsonResult GetProductDetails(string id)
        {
            try
            {
                id = id?.Trim();
                var product = db.Products.FirstOrDefault(p => p.product_id == id && p.status == "Available" && p.Category.status == "Active");
                if (product == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm" }, JsonRequestBehavior.AllowGet);
                }
                if (!OrderRules.ProductIdsWithRecipes(db, new[] { product.product_id }).Contains(product.product_id.Trim()))
                {
                    return Json(new { success = false, message = "Món này chưa có công thức nên tạm thời không thể đặt." },
                        JsonRequestBehavior.AllowGet);
                }

                var sizes = db.ProductSizes.AsNoTracking().Where(s => s.product_id == id && s.status == "Active").ToList();
                var availableSizes = new HashSet<string>(OrderRules.AvailableMenuSizes(db, sizes).Select(s => s.size_id));

                var toppings = OrderRules.AllowedProductToppings(db, id).ToList();
                var availableToppings = OrderRules.AvailableToppingIds(db, toppings);

                return Json(new
                {
                    success = true,
                    message = "Lấy dữ liệu thành công",
                    data = new
                    {
                        ProductId = product.product_id,
                        Name = product.name,
                        ImageUrl = product.image_url,
                        Sizes = sizes.Select(s => new
                        {
                            SizeId = s.size_id.Trim(), SizeName = s.size_name, Price = s.price_add,
                            Available = availableSizes.Contains(s.size_id)
                        }).ToList(),
                        Toppings = toppings.Select(t => new
                        {
                            ToppingId = t.topping_id.Trim(), ToppingName = t.name, Price = t.price,
                            HasIngredient = OrderRules.HasToppingIngredient(t),
                            Available = availableToppings.Contains(t.topping_id.Trim())
                        }).ToList()
                    }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message }, JsonRequestBehavior.AllowGet);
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
    }
}
