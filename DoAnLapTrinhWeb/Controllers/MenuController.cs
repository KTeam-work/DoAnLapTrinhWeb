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
        public ActionResult Index()
        {
            
            ViewBag.Categories = db.Categories
                                   .Where(c => c.status == "Active")
                                   .ToList();

            var userId = CurrentUserId;
            if (!string.IsNullOrEmpty(userId))
            {
                var ids = db.Favorites.Where(f => f.UserId == userId)
                    .Select(f => f.ProductId).ToList();
                ViewBag.FavoriteIds = new HashSet<string>(ids.Select(id => id.Trim()), StringComparer.OrdinalIgnoreCase);
            }

            var products = db.Products.Where(p => p.Category.status == "Active").ToList();
            ViewBag.InStockProducts = InStockProducts(products);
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

            ViewBag.ShowFavorites = true;
            ViewBag.InStockProducts = InStockProducts(products);
            return View("Index", products);
        }

        private HashSet<string> InStockProducts(IEnumerable<Product> products)
        {
            var productIds = products.Where(p => p.status == "Available").Select(p => p.product_id).ToArray();
            var sizes = db.ProductSizes.AsNoTracking().Where(s => productIds.Contains(s.product_id) && s.status == "Active").ToList();
            return new HashSet<string>(OrderRules.AvailableMenuSizes(db, sizes, WarehouseStockService.GetSellableIssueStock(db))
                .Select(s => s.product_id.Trim()), StringComparer.OrdinalIgnoreCase);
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
                var product = db.Products.FirstOrDefault(p => p.product_id == id && p.status == "Available" && p.Category.status == "Active");
                if (product == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm" }, JsonRequestBehavior.AllowGet);
                }

                var stock = WarehouseStockService.GetSellableIssueStock(db);
                var sizes = db.ProductSizes.AsNoTracking().Where(s => s.product_id == id && s.status == "Active").ToList();
                var availableSizes = new HashSet<string>(OrderRules.AvailableMenuSizes(db, sizes, stock).Select(s => s.size_id));

                var toppings = db.ProductToppings
                    .Where(pt => pt.product_id == id && pt.is_allowed && pt.Topping.status == "Active")
                    .Select(pt => pt.Topping).ToList();
                var ingredientIds = toppings.Where(t => t.ingredient_id != null).Select(t => t.ingredient_id).Distinct().ToArray();
                var ingredients = db.Ingredients.Where(i => ingredientIds.Contains(i.ingredient_id)).ToList()
                    .ToDictionary(i => i.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);

                return Json(new
                {
                    success = true,
                    message = "Lấy dữ liệu thành công",
                    data = new
                    {
                        ProductId = product.product_id,
                        Name = product.name,
                        BasePrice = product.base_price,
                        ImageUrl = product.image_url,
                        Sizes = sizes.Select(s => new
                        {
                            SizeId = s.size_id.Trim(), SizeName = s.size_name, PriceAdd = s.price_add,
                            Available = availableSizes.Contains(s.size_id)
                        }).ToList(),
                        Toppings = toppings.Select(t => new
                        {
                            ToppingId = t.topping_id.Trim(), ToppingName = t.name, Price = t.price,
                            Available = t.ingredient_id == null ||
                                (ingredients.TryGetValue(t.ingredient_id.Trim(), out var ingredient) &&
                                 OrderRules.HasIssueStock(stock, ingredient, t.ingredient_quantity.GetValueOrDefault()))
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
