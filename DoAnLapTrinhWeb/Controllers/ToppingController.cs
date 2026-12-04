using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class ToppingController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // 1. INDEX: Lấy danh sách Topping từ CSDL
        public ActionResult Index()
        {
            var mainWarehouseId = WarehouseStockService.GetMainWarehouseId(db);
            var warehouses = db.Warehouses.OrderBy(w => w.name).ToList();
            var warehouseNames = warehouses.ToDictionary(w => w.id, w => w.name);
            var stockLocations = WarehouseStockService.GetStockLocations(db, includeEmpty: true);
            var toppings = db.Toppings.Select(t => new
                {
                    t.topping_id, t.name, t.price, t.status, t.ingredient_id, t.ingredient_quantity, t.issue_warehouse_id,
                    Ingredient = db.Ingredients.Where(i => i.ingredient_id == t.ingredient_id)
                        .Select(i => new { i.name, i.unit, i.issue_warehouse_id }).FirstOrDefault(),
                    ProductCount = db.ProductToppings.Count(pt => pt.topping_id == t.topping_id),
                    HasOrderHistory = db.OrderDetailToppings.Any(ot => ot.topping_id == t.topping_id)
                })
                .ToList()
                .Select(t => new
                {
                    Id = t.topping_id.Trim(),
                    Name = t.name,
                    Short = t.name.Length >= 2 ? t.name.Substring(0, 2).ToUpper() : t.name.ToUpper(),
                    Price = t.price,
                    IngredientId = t.ingredient_id?.Trim(),
                    IngredientQuantity = t.ingredient_quantity,
                    IngredientName = t.Ingredient?.name,
                    IngredientUnit = t.Ingredient?.unit,
                    WarehouseId = t.Ingredient == null ? (int?)null : t.issue_warehouse_id ?? t.Ingredient.issue_warehouse_id ?? mainWarehouseId,
                    WarehouseName = t.Ingredient == null ? null : warehouseNames[t.issue_warehouse_id ?? t.Ingredient.issue_warehouse_id ?? mainWarehouseId],
                    t.ProductCount,
                    CanDelete = t.ProductCount == 0 && !t.HasOrderHistory,
                    Status = t.status == "Active" || t.status == "Đang bán" ? "Đang bán" : "Ngừng bán"
                })
                .ToList();

            ViewBag.ToppingsList = toppings;
            ViewBag.Warehouses = warehouses;
            ViewBag.Ingredients = db.Ingredients
                .Where(i => !i.is_order_bag && (i.status == "Active" || db.Toppings.Any(t => t.ingredient_id == i.ingredient_id)))
                .OrderBy(i => i.name).ToList()
                .Select(i => new
                {
                    Id = i.ingredient_id.Trim(), Name = i.name, Unit = i.unit, Active = i.status == "Active",
                    WarehouseIds = stockLocations[i.ingredient_id.Trim()].Select(row => row.warehouse_id)
                        .Append(i.issue_warehouse_id ?? mainWarehouseId).Distinct().ToArray()
                }).ToList();
            ViewBag.NextToppingId = NextToppingId(toppings.Select(t => t.Id));
            return View();
        }

        private static string NextToppingId(IEnumerable<string> ids)
        {
            int max = 0;
            foreach (var id in ids)
            {
                var code = id.Trim();
                if (code.StartsWith("TOP", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(code.Substring(3), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                    max = Math.Max(max, number);
            }

            return max < 9999999 ? "TOP" + (max + 1).ToString("D2", CultureInfo.InvariantCulture) : null;
        }

        private string ValidateTopping(string name, decimal price)
        {
            if (string.IsNullOrEmpty(name)) return "Vui lòng nhập tên topping.";
            if (name.Length > 100) return "Tên topping chỉ được tối đa 100 ký tự.";
            if ((ModelState["price"]?.Errors.Count ?? 0) > 0 || !OrderRules.ValidPrice(price))
                return "Giá topping phải không âm và có tối đa hai chữ số thập phân.";
            return null;
        }

        private string ValidateIngredient(string ingredientId, decimal? quantity, int? warehouseId, Topping existing = null,
            bool allowInactive = false)
        {
            if (!warehouseId.HasValue || !db.Warehouses.Any(w => w.id == warehouseId.Value))
                return "Vui lòng chọn kho xuất hợp lệ.";
            if (string.IsNullOrEmpty(ingredientId)) return "Vui lòng chọn nguyên liệu trong kho.";
            if (!quantity.HasValue || quantity <= 0m || quantity > 999999999.999m ||
                decimal.Round(quantity.Value, 3) != quantity.Value)
                return "Định lượng mỗi phần phải lớn hơn 0 và có tối đa ba chữ số thập phân.";
            var ingredient = db.Ingredients.FirstOrDefault(i => i.ingredient_id == ingredientId && !i.is_order_bag && (i.status == "Active" || allowInactive));
            if (ingredient == null)
                return "Vui lòng chọn nguyên liệu đang sử dụng.";
            var defaultWarehouseId = ingredient.issue_warehouse_id ?? WarehouseStockService.GetMainWarehouseId(db);
            if (warehouseId != defaultWarehouseId && !(existing?.issue_warehouse_id == warehouseId &&
                string.Equals(existing.ingredient_id?.Trim(), ingredientId, StringComparison.OrdinalIgnoreCase)) &&
                !WarehouseStockService.GetStockByWarehouse(db, warehouseId.Value).ContainsKey(ingredientId))
                return "Nguyên liệu chưa có tại kho đã chọn.";
            return null;
        }

        // 2. CREATE (POST): Thêm Topping mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string name, decimal price, string status, string ingredientId, decimal? ingredientQuantity, int? warehouseId)
        {
            name = name?.Trim();
            ingredientId = ingredientId?.Trim();
            var error = ValidateTopping(name, price);
            if (error != null) return Json(new { success = false, message = error });

            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    // Giữ khóa đến lúc lưu để hai yêu cầu thêm mới không lấy cùng mã.
                    var ids = db.Database.SqlQuery<string>("SELECT topping_id FROM dbo.Toppings WITH (UPDLOCK, HOLDLOCK)").ToList();
                    error = ValidateIngredient(ingredientId, ingredientQuantity, warehouseId);
                    if (error != null) return Json(new { success = false, message = error });
                    if (db.Toppings.Any(t => t.name == name))
                        return Json(new { success = false, message = "Tên topping đã tồn tại. Hãy chọn Sửa trên topping đó." });

                    var newId = NextToppingId(ids);
                    if (newId == null)
                        return Json(new { success = false, message = "Đã hết mã topping trong dãy TOP." });

                    db.Toppings.Add(new Topping
                    {
                        topping_id = newId, name = name, price = price,
                        ingredient_id = ingredientId, ingredient_quantity = ingredientQuantity,
                        issue_warehouse_id = warehouseId,
                        status = (status == "Đang bán" || status == "Active") ? "Active" : "Inactive"
                    });
                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, message = "Đã thêm topping " + newId + "." });
                }
            }
            catch (Exception ex) when (ex is System.Data.Entity.Infrastructure.DbUpdateException || ex is System.Data.SqlClient.SqlException)
            {
                return Json(new { success = false, message = "Không thể thêm topping. Hãy tải lại trang và thử lại." });
            }
        }

        // 3. EDIT (POST): Cập nhật Topping
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(string id, string name, decimal price, string status, string ingredientId, decimal? ingredientQuantity, int? warehouseId)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return Json(new { success = false, message = "Mã topping không hợp lệ." });
                }

                string trimId = id.Trim();
                var item = db.Toppings.FirstOrDefault(t => t.topping_id.Trim() == trimId);
                if (item == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy topping cần sửa." });
                }

                name = name?.Trim();
                ingredientId = ingredientId?.Trim();
                var selling = status == "Đang bán" || status == "Active";
                var keepingInactiveIngredient = !selling &&
                    string.Equals(item.ingredient_id?.Trim(), ingredientId, StringComparison.OrdinalIgnoreCase);
                var error = ValidateTopping(name, price) ??
                    ValidateIngredient(ingredientId, ingredientQuantity, warehouseId, item, keepingInactiveIngredient);
                if (error != null) return Json(new { success = false, message = error });
                if (db.Toppings.Any(t => t.name == name && t.topping_id != trimId))
                    return Json(new { success = false, message = "Tên topping đã tồn tại." });

                item.name = name;
                item.price = price;
                item.status = selling ? "Active" : "Inactive";
                item.ingredient_id = ingredientId;
                item.ingredient_quantity = ingredientQuantity;
                item.issue_warehouse_id = warehouseId;

                db.Entry(item).State = EntityState.Modified;
                db.SaveChanges();

                return Json(new { success = true, message = "Cập nhật topping thành công!" });
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể cập nhật topping. Hãy tải lại trang và thử lại." });
            }
        }

        // 4. DELETE (POST): Xóa Topping
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id, bool stopSelling = false)
        {
            if (string.IsNullOrWhiteSpace(id))
                return Json(new { success = false, message = "Mã topping không hợp lệ." });

            string trimId = id.Trim();
            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    var item = db.Toppings.SingleOrDefault(t => t.topping_id == trimId);
                    if (item == null)
                        return Json(new { success = false, message = "Không tìm thấy topping cần xử lý." });

                    if (stopSelling)
                    {
                        item.status = "Inactive";
                        db.SaveChanges();
                        transaction.Commit();
                        return Json(new { success = true, message = "Đã ngừng bán topping." });
                    }

                    if (db.OrderDetailToppings.Any(ot => ot.topping_id == trimId))
                        return Json(new { success = false, message = "Topping đã có trong đơn hàng. Hãy tải lại trang và chọn Ngừng bán." });

                    if (db.ProductToppings.Any(pt => pt.topping_id == trimId))
                        return Json(new { success = false, message = "Topping đang gắn với món. Hãy tải lại trang và chọn Ngừng bán." });

                    db.Toppings.Remove(item);
                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, message = "Xóa topping thành công!" });
                }
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể cập nhật topping. Hãy tải lại trang và thử lại." });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
