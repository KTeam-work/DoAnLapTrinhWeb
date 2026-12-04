using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models; // Namespace chứa các file Model Entity và DbContext
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class RecipeController : Controller
    {
        // Khởi tạo DbContext kết nối cơ sở dữ liệu
        // Nếu tên DbContext của bạn là QuanLyTraSuaEntities hoặc tên khác, hãy đổi lại cho đúng
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // GET: Recipe/Index (Trang giao diện quản trị công thức)
        public ActionResult Index()
        {
            return View();
        }

        // 1. LẤY DANH SÁCH MÓN ĐỒ UỐNG (Cột trái)
        [HttpGet]
        public JsonResult GetDrinkList()
        {
            try
            {
                var products = db.Products
                    .Include(p => p.Category)
                    .Include(p => p.ProductSizes)
                    .AsEnumerable()
                    .Select(p => new
                    {
                        id = p.product_id.Trim(),
                        code = p.product_id.Trim(),
                        name = p.name,
                        category = p.Category != null ? p.Category.category_name : "Trà sữa",
                        status = p.status ?? "Active",
                        desc = p.description ?? "Chưa có mô tả công thức.",
                        min_size_price = p.ProductSizes.Where(s => s.status == "Active").Select(s => (decimal?)s.price_add).Min()
                    }).ToList();

                return Json(new { success = true, data = products }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi tải danh sách món: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // 2. LẤY CHI TIẾT CÔNG THỨC & CÁC SIZE CỦA 1 MÓN
        [HttpGet]
        public JsonResult GetRecipeDetail(string productId)
        {
            try
            {
                if (string.IsNullOrEmpty(productId))
                {
                    return Json(new { success = false, message = "Mã sản phẩm không hợp lệ." }, JsonRequestBehavior.AllowGet);
                }

                productId = productId.Trim();
                var product = db.Products.Find(productId);
                if (product == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm trong hệ thống." }, JsonRequestBehavior.AllowGet);
                }

                // Lấy danh sách Size theo đúng model ProductSize (price_add, size_name, size_id)
                var sizes = db.ProductSizes
                    .Where(s => s.product_id == productId && (s.status == "Active" || string.IsNullOrEmpty(s.status)))
                    .AsEnumerable()
                    .Select(s => new
                    {
                        size_id = s.size_id.Trim(),
                        size_name = s.size_name,
                        price_add = s.price_add
                    }).ToList();

                var stockLocations = WarehouseStockService.GetStockLocations(db);
                var mainWarehouseId = WarehouseStockService.GetMainWarehouseId(db);
                var warehouseNames = db.Warehouses.ToDictionary(w => w.id, w => w.name);
                // Lấy danh sách định lượng nguyên liệu trong bảng Recipe
                var recipes = db.Recipes
                    .Include(r => r.Ingredient)
                    .Where(r => r.product_id == productId)
                    .AsEnumerable()
                    .Select(r =>
                    {
                        var ingredientId = r.ingredient_id.Trim();
                        var warehouseId = WarehouseStockService.RecipeIssueWarehouseId(r, mainWarehouseId);
                        return new
                        {
                            recipe_id = r.recipe_id.Trim(),
                            ingredient_id = ingredientId,
                            ingredient_name = r.Ingredient?.name ?? "N/A",
                            unit = !string.IsNullOrEmpty(r.unit) ? r.unit : r.Ingredient?.unit ?? "",
                            warehouse_name = warehouseNames.TryGetValue(warehouseId, out var warehouseName) ? warehouseName : "",
                            stock = stockLocations[ingredientId].FirstOrDefault(s => s.warehouse_id == warehouseId)?.quantity_in_stock ?? 0m,
                            quantity = r.quantity,
                            size_id = r.size_id?.Trim()
                        };
                    }).ToList();

                return Json(new
                {
                    success = true,
                    product = new
                    {
                        id = product.product_id.Trim(),
                        name = product.name,
                        desc = product.description
                    },
                    sizes = sizes,
                    recipes = recipes
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi tải chi tiết: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // 3. LẤY DANH SÁCH NGUYÊN LIỆU KHẢ DỤNG ĐỂ NẠP DROPDOWN MODAL
        [HttpGet]
        public JsonResult GetAvailableIngredients()
        {
            try
            {
                var stockLocations = WarehouseStockService.GetStockLocations(db);
                var mainWarehouseId = WarehouseStockService.GetMainWarehouseId(db);
                var warehouses = db.Warehouses.OrderBy(w => w.name).Select(w => new { w.id, w.name }).ToList();
                var warehouseNames = warehouses.ToDictionary(w => w.id, w => w.name);
                var list = db.Ingredients
                    .Where(i => !i.is_order_bag && (i.status == "Active" || string.IsNullOrEmpty(i.status)))
                    .OrderBy(i => i.name)
                    .AsEnumerable()
                    .Select(i =>
                    {
                        var id = i.ingredient_id.Trim();
                        var issueWarehouseId = i.issue_warehouse_id ?? mainWarehouseId;
                        return new
                        {
                            id, i.name, i.unit, issueWarehouseId,
                            issueWarehouseName = warehouseNames.TryGetValue(issueWarehouseId, out var name) ? name : "",
                            stockLocations = stockLocations[id].Select(stock => new
                            {
                                warehouseId = stock.warehouse_id,
                                stock = stock.quantity_in_stock
                            }).ToList()
                        };
                    }).ToList();

                return Json(new { success = true, data = list, warehouses }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi tải nguyên liệu: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // tự động tăng mã
        private string GenerateNextRecipeId()
        {
            // Lấy tất cả các mã recipe_id hiện có trong DB
            var existingIds = db.Recipes.Select(r => r.recipe_id).ToList();

            int maxNumber = 0;
            foreach (var rawId in existingIds)
            {
                if (string.IsNullOrWhiteSpace(rawId)) continue;
                string id = rawId.Trim(); // Cắt bỏ khoảng trắng do NCHAR(10)

                // Nếu mã bắt đầu bằng "RCP"
                if (id.StartsWith("RCP", StringComparison.OrdinalIgnoreCase))
                {
                    // Cắt phần số phía sau ra để parse (ví dụ "RCP003" lấy ra "003")
                    string numberPart = id.Substring(3);
                    if (int.TryParse(numberPart, out int number))
                    {
                        if (number > maxNumber)
                        {
                            maxNumber = number;
                        }
                    }
                }
            }

            return "RCP" + (maxNumber + 1).ToString("D3");
        }

        // 4.Thêm hoặc cập nhập
        [HttpPost]
        public JsonResult SaveRecipeItem(string productId, string ingredientId, decimal quantity, string unit, string sizeId,
            int? warehouseId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(productId) || string.IsNullOrWhiteSpace(ingredientId))
                {
                    return Json(new { success = false, message = "Thiếu thông tin sản phẩm hoặc nguyên liệu." });
                }

                if (quantity <= 0 || quantity > 999999999.999m || decimal.Round(quantity, 3) != quantity)
                {
                    return Json(new { success = false, message = "Định lượng phải lớn hơn 0 và có tối đa ba chữ số thập phân." });
                }

                productId = productId.Trim();
                ingredientId = ingredientId.Trim();
                sizeId = string.IsNullOrWhiteSpace(sizeId) ? null : sizeId.Trim();

                var ingredient = db.Ingredients.FirstOrDefault(i => i.ingredient_id == ingredientId && i.status == "Active");
                if (ingredient == null || !db.Products.Any(p => p.product_id == productId) ||
                    (sizeId != null && !db.ProductSizes.Any(s => s.size_id == sizeId && s.product_id == productId)))
                    return Json(new { success = false, message = "Sản phẩm, size hoặc nguyên liệu không hợp lệ." });
                if (ingredient.is_order_bag)
                    return Json(new { success = false, message = "Túi đóng gói được tính theo đơn hàng." });

                if (!ModelState.IsValidField(nameof(warehouseId)) ||
                    (warehouseId.HasValue && !db.Warehouses.Any(w => w.id == warehouseId.Value)))
                    return Json(new { success = false, message = "Kho xuất pha chế không hợp lệ." });

                if (!string.IsNullOrWhiteSpace(unit) && !string.Equals(unit.Trim(), ingredient.unit.Trim(), StringComparison.OrdinalIgnoreCase))
                    return Json(new { success = false, message = "Định lượng phải dùng đơn vị tồn kho: " + ingredient.unit + "." });
                unit = ingredient.unit;

                // Kiểm tra xem đã có công thức này chưa
                var existRecipe = db.Recipes.FirstOrDefault(r => r.product_id == productId
                                                              && r.ingredient_id == ingredientId
                                                              && r.size_id == sizeId);

                if (existRecipe != null)
                {
                    // Cập nhật
                    existRecipe.quantity = quantity;
                    existRecipe.unit = unit;
                    if (warehouseId.HasValue) existRecipe.issue_warehouse_id = warehouseId;
                }
                else
                {
                    // sinh mã
                    string nextRecipeId = GenerateNextRecipeId();

                    var newRecipe = new Recipe
                    {
                        recipe_id = nextRecipeId,
                        product_id = productId,
                        ingredient_id = ingredientId,
                        quantity = quantity,
                        unit = unit,
                        size_id = sizeId,
                        issue_warehouse_id = warehouseId
                    };

                    db.Recipes.Add(newRecipe);
                }

                db.SaveChanges();
                return Json(new { success = true, message = "Lưu công thức thành công!" });
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                var errorMessages = ex.EntityValidationErrors
                    .SelectMany(x => x.ValidationErrors)
                    .Select(x => $"{x.PropertyName}: {x.ErrorMessage}");
                return Json(new { success = false, message = "Lỗi dữ liệu: " + string.Join("; ", errorMessages) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi khi lưu: " + ex.Message });
            }
        }

        // 5. XÓA NGUYÊN LIỆU RA KHỎI CÔNG THỨC MÓN
        [HttpPost]
        public JsonResult DeleteRecipeItem(string recipeId)
        {
            try
            {
                if (string.IsNullOrEmpty(recipeId))
                {
                    return Json(new { success = false, message = "Mã công thức không hợp lệ." });
                }

                recipeId = recipeId.Trim();
                var recipe = db.Recipes.Find(recipeId);
                if (recipe != null)
                {
                    db.Recipes.Remove(recipe);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa nguyên liệu khỏi công thức thành công." });
                }

                return Json(new { success = false, message = "Không tìm thấy dòng công thức cần xóa." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi khi xóa: " + ex.Message });
            }
        }

        // Giải phóng vùng nhớ DbContext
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
