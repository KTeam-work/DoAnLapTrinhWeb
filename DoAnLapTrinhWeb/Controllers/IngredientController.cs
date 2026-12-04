using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class IngredientController : Controller
    {

        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();
        // GET: Ingredient

        public ActionResult Index(string searchString, int? warehouseId)
        {
            IQueryable<Ingredient> inter = db.Ingredients.AsNoTracking();
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.ToLower().Trim();
                inter =inter.Where(i => i.ingredient_id.ToLower().Contains(searchString)
                                          || i.name.ToLower().Contains(searchString));
            
            }

            var ingredients = inter.ToList();
            var warehouses = db.Warehouses.OrderBy(w => w.name).ToList();
            if (warehouseId.HasValue)
            {
                if (!warehouses.Any(w => w.id == warehouseId.Value))
                    return HttpNotFound();

                var stockByIngredient = WarehouseStockService.GetStockByWarehouse(db, warehouseId.Value);
                foreach (var ingredient in ingredients)
                    ingredient.quantity_in_stock = stockByIngredient.TryGetValue(ingredient.ingredient_id.Trim(), out var stock)
                        ? stock
                        : 0m;
            }

            ViewBag.Warehouses = warehouses;
            ViewBag.MainWarehouseId = WarehouseStockService.GetMainWarehouseId(db);
            ViewBag.SelectedWarehouseId = warehouseId;
            return View(ingredients);
        }

        public ActionResult Create()
        {
            var lastid = db.Ingredients.OrderByDescending(t => t.ingredient_id).Select(x => x.ingredient_id).FirstOrDefault();

            int numberid = 1;
            if(lastid != null && lastid.Trim().Length > 2)
            {
                if(int.TryParse(lastid.Trim().Substring(3),out int current))
                {
                    numberid = current + 1;
                }
            }

            string nextID = $"ING{numberid:D3}";

            var model = new Ingredient
            {
                ingredient_id = nextID,
                issue_warehouse_id = WarehouseStockService.GetMainWarehouseId(db),
                quantity_in_stock = 0,
                min_threshold = 0,
                status = "Active"
            };

            SetIssueWarehouseOptions(model.issue_warehouse_id);
            return View(model);
        }

        // POST: Ingredient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "ingredient_id,name,unit,quantity_in_stock,min_threshold,status,issue_warehouse_id,is_order_bag")] Ingredient ingredient)
        {
            if (string.IsNullOrWhiteSpace(ingredient.ingredient_id) || ingredient.ingredient_id.Trim().Length > 10)
            {
                ModelState.AddModelError("ingredient_id", "Mã nguyên liệu là bắt buộc và tối đa 10 ký tự.");
            }
            else
            {
                ingredient.ingredient_id = ingredient.ingredient_id.Trim().ToUpper();
                // Kiểm tra trùng khóa chính
                if (db.Ingredients.Any(i => i.ingredient_id.Trim().ToUpper() == ingredient.ingredient_id))
                {
                    ModelState.AddModelError("ingredient_id", "Mã nguyên liệu này đã tồn tại trong hệ thống.");
                }
            }

            ingredient.name = ingredient.name?.Trim();
            ingredient.unit = ingredient.unit?.Trim();
            ingredient.status = ingredient.status ?? "Active";

            if (string.IsNullOrEmpty(ingredient.name) || ingredient.name.Length > 100)
            {
                ModelState.AddModelError("name", "Tên nguyên liệu là bắt buộc và tối đa 100 ký tự.");
            }
            else if (db.Ingredients.Any(i => i.name == ingredient.name))
            {
                ModelState.AddModelError("name", "Tên nguyên liệu này đã tồn tại.");
            }

            if (string.IsNullOrEmpty(ingredient.unit) || ingredient.unit.Length > 20)
            {
                ModelState.AddModelError("unit", "Đơn vị tính là bắt buộc và tối đa 20 ký tự.");
            }
            if (ingredient.status != "Active" && ingredient.status != "Inactive")
                ModelState.AddModelError("status", "Trạng thái sử dụng không hợp lệ.");

            ValidateQuantity(nameof(ingredient.quantity_in_stock), ingredient.quantity_in_stock, "Tồn kho khởi tạo");
            ValidateQuantity(nameof(ingredient.min_threshold), ingredient.min_threshold, "Định mức tối thiểu");
            ValidateIssueWarehouse(ingredient.issue_warehouse_id);
            ValidateOrderBag(ingredient);

            if (ModelState.IsValid)
            {
                try
                {
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        WarehouseStockService.LockOrderStock(db);
                        db.Ingredients.Add(ingredient);
                        db.SaveChanges();

                        if (ingredient.quantity_in_stock > 0)
                        {
                            var issueWarehouseId = ingredient.issue_warehouse_id.Value;
                            WarehouseStockService.IncreaseWarehouseStock(db, issueWarehouseId,
                                ingredient.ingredient_id, ingredient.quantity_in_stock);
                            var lotId = WarehouseStockService.AddLot(db, issueWarehouseId,
                                ingredient.ingredient_id, ingredient.quantity_in_stock);
                            WarehouseStockService.RecordTransaction(db, OrderRules.NewId("TX"),
                                ingredient.ingredient_id, issueWarehouseId, ingredient.quantity_in_stock,
                                "IN", null, null, "Tồn kho khởi tạo", RequestAccess.UserId(Session), DateTime.Now, lotId);
                            db.SaveChanges();
                        }

                        transaction.Commit();
                    }

                    TempData["SuccessMessage"] = $"Đã thêm nguyên liệu '{ingredient.name}'.";
                    return RedirectToAction("Index");
                }
                catch (DbUpdateException ex) when (IsOrderBagConflict(ex))
                {
                    ModelState.AddModelError("is_order_bag", "Đã có nguyên liệu được chọn làm túi đóng gói.");
                }
                catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
                {
                    if (db.Ingredients.Any(i => i.name == ingredient.name))
                        ModelState.AddModelError("name", "Tên nguyên liệu này đã tồn tại.");
                    else
                        ModelState.AddModelError("ingredient_id", "Mã nguyên liệu vừa được sử dụng. Vui lòng tải lại trang để lấy mã mới.");
                }
                catch (Exception ex) when (ex is DbUpdateException || ex is SqlException || ex is InvalidOperationException)
                {
                    Trace.TraceError("Could not create ingredient: {0}", ex);
                    ModelState.AddModelError("", "Không thể lưu nguyên liệu. Vui lòng thử lại.");
                }
            }

            SetIssueWarehouseOptions(ingredient.issue_warehouse_id);
            return View(ingredient);
        }

        private void SetIssueWarehouseOptions(int? selectedWarehouse)
        {
            var warehouses = db.Warehouses.OrderBy(w => w.name).ToList();
            ViewBag.IssueWarehouses = new SelectList(warehouses, "id", "name",
                selectedWarehouse ?? WarehouseStockService.GetMainWarehouseId(db));
        }

        private void ValidateIssueWarehouse(int? warehouseId)
        {
            if (!warehouseId.HasValue || !db.Warehouses.Any(w => w.id == warehouseId.Value))
                ModelState.AddModelError("issue_warehouse_id", "Vui lòng chọn kho xuất hợp lệ.");
        }

        private void ValidateOrderBag(Ingredient ingredient)
        {
            if (!ingredient.is_order_bag) return;

            var id = ingredient.ingredient_id?.Trim();
            var unit = ingredient.unit?.Trim().ToLowerInvariant();
            if (ingredient.status != "Active" || (unit != "cái" && unit != "cai" && unit != "túi" && unit != "tui"))
                ModelState.AddModelError("is_order_bag", "Túi đóng gói phải đang sử dụng và có đơn vị cái hoặc túi.");
            else if (db.Ingredients.Any(i => i.is_order_bag && i.ingredient_id != id))
                ModelState.AddModelError("is_order_bag", "Đã có nguyên liệu được chọn làm túi đóng gói.");
            else if (db.Recipes.Any(r => r.ingredient_id == id) || db.Toppings.Any(t => t.ingredient_id == id))
                ModelState.AddModelError("is_order_bag", "Hãy gỡ nguyên liệu khỏi công thức hoặc topping trước khi tính túi theo đơn.");
        }

        private static bool IsOrderBagConflict(DbUpdateException ex) =>
            ex.GetBaseException() is SqlException sql && (sql.Number == 2601 || sql.Number == 2627) &&
            sql.Message.Contains("UX_Ingredients_OrderBag");

        private void ValidateQuantity(string field, decimal quantity, string label)
        {
            if (quantity < 0 || quantity > 999999999.999m || decimal.Round(quantity, 3) != quantity)
                ModelState.AddModelError(field, $"{label} phải từ 0 đến 999.999.999,999 và có tối đa 3 chữ số thập phân.");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }


        // GET: Ingredient/Edit/IN001
        public ActionResult Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            id = id.Trim();
            var ingredient = db.Ingredients.Find(id);
            if (ingredient == null)
            {
                TempData["Error"] = "Không tìm thấy nguyên liệu yêu cầu!";
                return RedirectToAction("Index");
            }

            SetIssueWarehouseOptions(ingredient.issue_warehouse_id);
            return View(ingredient);
        }

        // POST: Ingredient/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "ingredient_id,name,unit,min_threshold,status,issue_warehouse_id,is_order_bag")] Ingredient ingredient)
        {
            SetIssueWarehouseOptions(ingredient.issue_warehouse_id);
            ValidateIssueWarehouse(ingredient.issue_warehouse_id);
            ValidateOrderBag(ingredient);
            if (string.IsNullOrWhiteSpace(ingredient.name))
            {
                ModelState.AddModelError("name", "Tên nguyên liệu không được để trống.");
            }

            if (string.IsNullOrWhiteSpace(ingredient.unit))
            {
                ModelState.AddModelError("unit", "Đơn vị tính không được để trống.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var itemInDb = db.Ingredients.Find(ingredient.ingredient_id.Trim());
                    if (itemInDb == null)
                    {
                        TempData["Error"] = "Nguyên liệu không tồn tại trong hệ thống!";
                        return RedirectToAction("Index");
                    }

                    var unitChanged = !string.Equals(itemInDb.unit.Trim(), ingredient.unit.Trim(), StringComparison.OrdinalIgnoreCase);
                    var stopping = itemInDb.status != "Inactive" && ingredient.status == "Inactive";
                    if ((unitChanged || stopping) && UsedInOpenBagOrder(itemInDb.ingredient_id))
                    {
                        ModelState.AddModelError("is_order_bag", "Túi đóng gói đang được dùng trong đơn chờ pha.");
                        ingredient.quantity_in_stock = itemInDb.quantity_in_stock;
                        return View(ingredient);
                    }
                    if ((unitChanged || stopping) &&
                        (db.Toppings.Any(t => t.ingredient_id == itemInDb.ingredient_id && (unitChanged || t.status == "Active")) ||
                         UsedInOpenToppingOrder(itemInDb.ingredient_id)))
                    {
                        ModelState.AddModelError("", "Nguyên liệu đang gắn với topping hoặc được dùng trong đơn chưa hoàn tất. Không thể đổi đơn vị hoặc ngừng dùng.");
                        ingredient.quantity_in_stock = itemInDb.quantity_in_stock;
                        return View(ingredient);
                    }

                    // Cập nhật các thông tin được phép sửa
                    itemInDb.name = ingredient.name.Trim();
                    itemInDb.unit = ingredient.unit.Trim();
                    itemInDb.issue_warehouse_id = ingredient.issue_warehouse_id;
                    itemInDb.is_order_bag = ingredient.is_order_bag;
                    itemInDb.min_threshold = ingredient.min_threshold;
                    itemInDb.status = ingredient.status ?? "Active";

                 

                    db.SaveChanges();

                    TempData["Success"] = $"Đã cập nhật thông tin nguyên liệu '{itemInDb.name}' thành công!";
                    return RedirectToAction("Index");
                }
                catch (DbUpdateException ex) when (IsOrderBagConflict(ex))
                {
                    ModelState.AddModelError("is_order_bag", "Đã có nguyên liệu được chọn làm túi đóng gói.");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi cập nhật: " + ex.Message);
                }
            }

            return View(ingredient);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return RedirectToAction("Index");

            var ingredient = db.Ingredients.Find(id.Trim());
            if (ingredient == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy nguyên liệu.";
                return RedirectToAction("Index");
            }

            if (db.Toppings.Any(t => t.ingredient_id == ingredient.ingredient_id && t.status == "Active") ||
                UsedInOpenToppingOrder(ingredient.ingredient_id))
            {
                TempData["ErrorMessage"] = "Nguyên liệu đang gắn với topping hoặc được dùng trong đơn chưa hoàn tất.";
                return RedirectToAction("Index");
            }
            if (ingredient.is_order_bag || UsedInOpenBagOrder(ingredient.ingredient_id))
            {
                TempData["ErrorMessage"] = "Túi đang được dùng để đóng đơn. Hãy bỏ cấu hình túi và xử lý các đơn chờ pha.";
                return RedirectToAction("Index");
            }

            // 1. Kiểm tra xem nguyên liệu đã dính dữ liệu nghiệp vụ chưa
            bool isUsedInRecipe = db.Recipes.Any(r => r.ingredient_id == id);
            bool isUsedInWarehouse = db.PurchaseOrderDetails.Any(p => p.ingredient_id == id)
                                  || db.InventoryTransactions.Any(t => t.ingredient_id == id)
                                  || db.OrderDetailToppings.Any(t => t.ingredient_id == id)
                                  || db.Orders.Any(o => o.bag_ingredient_id == id)
                                  || db.Toppings.Any(t => t.ingredient_id == id);

            if (isUsedInRecipe || isUsedInWarehouse || ingredient.quantity_in_stock > 0)
            {
                // nếu đã có khóa ngoại thì xóa mềm
                ingredient.status = "Inactive";
                db.SaveChanges();

                TempData["SuccessMessage"] = $"Nguyên liệu '{ingredient.name}' đã phát sinh lịch sử kho/công thức nên hệ thống đã tự động chuyển sang trạng thái [Tạm ngừng (Inactive)] để bảo toàn dữ liệu sổ sách.";
            }
            else
            {
                
                try
                {
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        db.Database.ExecuteSqlCommand(
                            "DELETE FROM dbo.WarehouseIngredientStocks WHERE ingredient_id = @p0 AND quantity_in_stock = 0",
                            ingredient.ingredient_id);
                        db.Ingredients.Remove(ingredient);
                        db.SaveChanges();
                        transaction.Commit();
                    }
                    TempData["SuccessMessage"] = $"Đã xóa hoàn toàn nguyên liệu '{ingredient.name}' khỏi hệ thống.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "Lỗi khi xóa: " + ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        private bool UsedInOpenToppingOrder(string ingredientId)
        {
            return db.OrderDetailToppings.Any(t => t.ingredient_id == ingredientId &&
                t.OrderDetail.Order.status != "Completed" && t.OrderDetail.Order.status != "Cancelled");
        }

        private bool UsedInOpenBagOrder(string ingredientId)
        {
            return db.Orders.Any(o => o.bag_ingredient_id == ingredientId && o.stock_consumed_at == null &&
                o.status != "Completed" && o.status != "Cancelled");
        }
    }



}
