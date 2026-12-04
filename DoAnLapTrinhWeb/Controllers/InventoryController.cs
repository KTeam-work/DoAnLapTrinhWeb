using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class InventoryController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // 1. TRANG LẬP PHIẾU NHẬP KHO
        // GET: Inventory/Index
        public ActionResult Index()
        {
            ViewBag.Suppliers = db.Suppliers
                .Where(s => s.status == "Active" || string.IsNullOrEmpty(s.status))
                .OrderBy(s => s.supplier_name)
                .ToList();

            ViewBag.Ingredients = db.Ingredients
                .Where(i => i.status == "Active" || string.IsNullOrEmpty(i.status))
                .ToList();

            ViewBag.Warehouses = db.Warehouses.OrderBy(w => w.id).ToList();
            ViewBag.NewPoId = GenerateNextPoId();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CreateSupplier(string name, string contactName, string phone, string email, string address)
        {
            name = name?.Trim();
            contactName = contactName?.Trim();
            phone = phone?.Trim();
            email = email?.Trim();
            address = address?.Trim();

            if (string.IsNullOrEmpty(name) || name.Length > 150)
                return Json(new { success = false, message = "Tên nhà cung cấp là bắt buộc và tối đa 150 ký tự." });
            if (string.IsNullOrEmpty(contactName) || contactName.Length > 100)
                return Json(new { success = false, message = "Tên người liên hệ là bắt buộc và tối đa 100 ký tự." });
            if (string.IsNullOrEmpty(phone) || phone.Length > 15 || !Regex.IsMatch(phone, @"\A\+?[0-9]{8,15}\z"))
                return Json(new { success = false, message = "Số điện thoại cần có từ 8 đến 15 chữ số, tối đa 15 ký tự kể cả dấu + ở đầu." });
            if (string.IsNullOrEmpty(email) || email.Length > 100 || !new EmailAddressAttribute().IsValid(email))
                return Json(new { success = false, message = "Vui lòng nhập email hợp lệ, tối đa 100 ký tự." });
            if ((address?.Length ?? 0) > 255)
                return Json(new { success = false, message = "Địa chỉ tối đa 255 ký tự." });

            if (db.Suppliers.Any(s => s.supplier_name == name))
                return Json(new { success = false, message = "Tên nhà cung cấp đã tồn tại." });
            if (db.Suppliers.Any(s => s.phone == phone))
                return Json(new { success = false, message = "Số điện thoại nhà cung cấp đã tồn tại." });
            if (db.Suppliers.Any(s => s.email == email))
                return Json(new { success = false, message = "Email nhà cung cấp đã tồn tại." });

            var supplier = new Supplier
            {
                supplier_id = OrderRules.NewId("SUP"),
                supplier_name = name,
                contact_name = contactName,
                phone = phone,
                email = email,
                address = string.IsNullOrEmpty(address) ? null : address,
                status = "Active",
                created_at = DateTime.Now
            };

            db.Suppliers.Add(supplier);
            try
            {
                db.SaveChanges();
                return Json(new { success = true, id = supplier.supplier_id, name = supplier.supplier_name });
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
            {
                return Json(new { success = false, message = "Tên nhà cung cấp, số điện thoại hoặc email đã tồn tại." });
            }
        }

        // 2. TRANG LỊCH SỬ NHẬP KHO
        // GET: Inventory/LichSuNhap
        public ActionResult LichSuNhap()
        {
            var list = db.PurchaseOrders
                .Include(p => p.Supplier)
                .Include(p => p.User)
                .Include(p => p.PurchaseOrderDetails)
                .OrderByDescending(p => p.created_at)
                .ToList();

            ViewBag.TotalOrders = list.Count;
            ViewBag.TotalSpentThisMonth = list
                .Where(p => p.status == "Completed" && p.created_at.Month == DateTime.Now.Month && p.created_at.Year == DateTime.Now.Year)
                .Sum(p => (decimal?)p.total_amount) ?? 0;
            ViewBag.TotalSuppliers = db.Suppliers.Count(s => s.status == "Active" || string.IsNullOrEmpty(s.status));

            return View(list);
        }

        [HttpGet]
        public ActionResult TonTheoLo(int? warehouseId)
        {
            ViewBag.WarehouseFilter = GetWarehouseFilter(warehouseId);
            ViewBag.WarehouseId = warehouseId;
            ViewBag.Today = DateTime.Today;
            var lots = db.Database.SqlQuery<InventoryLot>(
                "SELECT l.lot_id AS Id, w.name AS Warehouse, i.name AS Ingredient, i.unit AS Unit, " +
                "l.batch_no AS Batch, l.expiry_date AS Expiry, l.quantity_remaining AS Remaining, RTRIM(p.po_id) AS PurchaseOrderId " +
                "FROM dbo.WarehouseIngredientLots l JOIN dbo.Warehouses w ON w.id = l.warehouse_id " +
                "JOIN dbo.Ingredients i ON i.ingredient_id = l.ingredient_id " +
                "LEFT JOIN dbo.PurchaseOrderDetails p ON p.po_detail_id = l.po_detail_id " +
                "WHERE l.quantity_remaining > 0 AND (@p0 = 0 OR l.warehouse_id = @p0) " +
                "ORDER BY w.name, i.name, CASE WHEN l.expiry_date IS NULL THEN 1 ELSE 0 END, l.expiry_date, l.lot_id",
                warehouseId.GetValueOrDefault()).ToList();
            return View(lots);
        }

        [HttpGet]
        public ActionResult LichSuXuat(int? warehouseId, string orderId, int page = 1)
        {
            const int pageSize = 50;
            page = Math.Max(1, Math.Min(page, int.MaxValue / pageSize));
            orderId = orderId?.Trim() ?? "";
            ViewBag.WarehouseFilter = GetWarehouseFilter(warehouseId);
            ViewBag.WarehouseId = warehouseId;
            ViewBag.OrderId = orderId;
            ViewBag.PageNumber = page;

            var issues = db.Database.SqlQuery<InventoryLotIssue>(
                "SELECT t.created_at AS IssuedAt, RTRIM(d.order_id) AS OrderId, w.name AS Warehouse, " +
                "i.name AS Ingredient, i.unit AS Unit, l.batch_no AS Batch, l.expiry_date AS Expiry, t.quantity AS Quantity, t.reason AS Reason " +
                "FROM dbo.InventoryTransactions t JOIN dbo.Warehouses w ON w.id = t.warehouse_id " +
                "JOIN dbo.Ingredients i ON i.ingredient_id = t.ingredient_id " +
                "LEFT JOIN dbo.WarehouseIngredientLots l ON l.lot_id = t.lot_id " +
                "LEFT JOIN dbo.OrderDetails d ON d.order_detail_id = t.order_detail_id " +
                "WHERE t.type = 'OUT' AND (@p0 = 0 OR t.warehouse_id = @p0) AND (@p1 = N'' OR d.order_id = @p1) " +
                "ORDER BY t.created_at DESC, t.transaction_id DESC OFFSET @p2 ROWS FETCH NEXT @p3 ROWS ONLY",
                warehouseId.GetValueOrDefault(), orderId, (page - 1) * pageSize, pageSize + 1).ToList();

            ViewBag.HasNextPage = issues.Count > pageSize;
            return View(issues.Take(pageSize).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanLoTon(int lotId, string quantity, string batch, string expiry, int? warehouseId)
        {
            var actor = RequestAccess.UserId(Session);
            batch = batch?.Trim();
            if (lotId <= 0 || string.IsNullOrEmpty(actor) || string.IsNullOrWhiteSpace(batch) || batch.Length > 80 ||
                !decimal.TryParse(quantity?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
                amount <= 0 || amount > 999999999.999m || decimal.Round(amount, 3) != amount ||
                !DateTime.TryParseExact(expiry, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiryDate) ||
                expiryDate.Year < 1753)
            {
                TempData["LotError"] = "Nhập mã lô, hạn sử dụng và số lượng hợp lệ (tối đa 3 chữ số thập phân).";
                return RedirectToAction("TonTheoLo", new { warehouseId });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                    WarehouseStockService.VerifyOpeningLot(db, lotId, amount, batch, expiryDate, actor);
                    transaction.Commit();
                    TempData["LotSuccess"] = "Đã cập nhật thông tin lô tồn.";
                }
                catch (InvalidOperationException ex) { TempData["LotError"] = ex.Message; }
                catch (SqlException) { TempData["LotError"] = "Không thể cập nhật lô tồn. Vui lòng thử lại."; }
            }

            return RedirectToAction("TonTheoLo", new { warehouseId });
        }

        private SelectList GetWarehouseFilter(int? warehouseId)
        {
            return new SelectList(db.Warehouses.OrderBy(w => w.name).ToList(), "id", "name", warehouseId);
        }

        private const string TransferSummarySql =
            "SELECT t.transfer_id AS Id, t.transfer_number AS Number, s.name AS Source, d.name AS Destination, " +
            "u.full_name AS CreatedBy, t.created_at AS CreatedAt, t.note AS Note " +
            "FROM dbo.WarehouseTransfers t JOIN dbo.Warehouses s ON s.id = t.source_warehouse_id " +
            "JOIN dbo.Warehouses d ON d.id = t.destination_warehouse_id JOIN dbo.Users u ON u.user_id = t.created_by ";

        [HttpGet]
        public ActionResult ChuyenKho(int? sourceWarehouseId, Guid? id)
        {
            ViewBag.TransferReady = db.Database.SqlQuery<int>(
                "SELECT CASE WHEN OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NOT NULL " +
                "AND OBJECT_ID(N'dbo.WarehouseTransferLines', N'U') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
            if (ViewBag.TransferReady == false)
                return View(new List<WarehouseTransfer>());

            ViewBag.SourceWarehouses = GetWarehouseFilter(sourceWarehouseId);
            ViewBag.DestinationWarehouses = GetWarehouseFilter(null);
            ViewBag.TransferId = Guid.NewGuid();
            if (id.HasValue)
            {
                var receipt = db.Database.SqlQuery<WarehouseTransfer>(TransferSummarySql + "WHERE t.transfer_id = @p0", id.Value)
                    .SingleOrDefault();
                if (receipt == null) return HttpNotFound();
                receipt.Lots = db.Database.SqlQuery<WarehouseTransferLot>(
                    "SELECT l.lot_id AS Id, RTRIM(i.ingredient_id) AS IngredientId, i.name AS Ingredient, i.unit AS Unit, " +
                    "l.batch_no AS Batch, l.expiry_date AS Expiry, d.quantity AS Quantity " +
                    "FROM dbo.WarehouseTransferLines d JOIN dbo.WarehouseIngredientLots l ON l.lot_id = d.source_lot_id " +
                    "JOIN dbo.Ingredients i ON i.ingredient_id = l.ingredient_id " +
                    "WHERE d.transfer_id = @p0 ORDER BY i.name, l.expiry_date, l.lot_id", id.Value).ToList();
                ViewBag.Receipt = receipt;
            }

            return View(db.Database.SqlQuery<WarehouseTransfer>(
                TransferSummarySql + "ORDER BY t.transfer_number DESC OFFSET 0 ROWS FETCH NEXT 25 ROWS ONLY").ToList());
        }

        [HttpGet]
        public JsonResult LoChuyenKho(int sourceWarehouseId)
        {
            var today = DateTime.Today;
            var available = WarehouseStockService.GetSellableStock(db, sourceWarehouseId, "", today);
            var lots = WarehouseStockService.GetTransferLots(db, sourceWarehouseId, today)
                .Where(l => available.TryGetValue(l.IngredientId, out var free) && free > 0)
                .Select(l => new
                {
                    l.Id, l.Ingredient, l.Unit, l.Batch,
                    Expiry = l.Expiry.ToString("dd/MM/yyyy"),
                    Quantity = Math.Min(l.Quantity, available[l.IngredientId])
                });
            return Json(lots, JsonRequestBehavior.AllowGet);
        }

        public class TransferLineInput
        {
            public int LotId { get; set; }
            public string Quantity { get; set; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult LuuPhieuChuyenKho(Guid? transferId, int? sourceWarehouseId, int? destinationWarehouseId,
            List<TransferLineInput> lines, string note)
        {
            var actor = RequestAccess.UserId(Session);
            if (!ModelState.IsValid || string.IsNullOrEmpty(actor) || transferId.GetValueOrDefault() == Guid.Empty ||
                sourceWarehouseId.GetValueOrDefault() <= 0 || destinationWarehouseId.GetValueOrDefault() <= 0 ||
                sourceWarehouseId == destinationWarehouseId)
                return Json(new { success = false, message = "Vui lòng chọn kho nguồn và kho đích khác nhau." });

            note = note?.Trim();
            if (lines == null || lines.Count == 0 || lines.Count > 30 || (note?.Length ?? 0) > 250)
                return Json(new { success = false, message = "Phiếu cần từ 1 đến 30 lô. Ghi chú tối đa 250 ký tự." });

            var quantities = new Dictionary<int, decimal>();
            foreach (var line in lines)
            {
                if (line == null || line.LotId <= 0 || quantities.ContainsKey(line.LotId) ||
                    !decimal.TryParse(line.Quantity?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture, out var quantity) ||
                    quantity <= 0 || quantity > 999999999.999m || decimal.Round(quantity, 3) != quantity)
                    return Json(new { success = false, message = "Mỗi lô chỉ được chọn một lần. Số lượng phải lớn hơn 0 và có tối đa 3 chữ số thập phân." });
                quantities.Add(line.LotId, quantity);
            }

            var id = transferId.Value;
            var source = sourceWarehouseId.Value;
            var destination = destinationWarehouseId.Value;
            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    WarehouseStockService.LockOrderStock(db);
                    var previousActor = db.Database.SqlQuery<string>(
                        "SELECT RTRIM(created_by) FROM dbo.WarehouseTransfers WHERE transfer_id = @p0", id).SingleOrDefault();
                    if (previousActor == null)
                    {
                        if (db.Warehouses.Count(w => w.id == source || w.id == destination) != 2)
                            return Json(new { success = false, message = "Kho nguồn hoặc kho đích không tồn tại." });

                        WarehouseStockService.TransferStock(db, id, source, destination, quantities, note, actor, DateTime.Now);
                    }
                    else if (!string.Equals(previousActor, actor, StringComparison.OrdinalIgnoreCase))
                    {
                        return Json(new { success = false, message = "Phiếu đã được sử dụng. Vui lòng tải lại trang." });
                    }

                    transaction.Commit();
                }
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex) when (ex is SqlException || ex is DbUpdateException)
            {
                System.Diagnostics.Trace.TraceError("Could not transfer warehouse stock: {0}", ex);
                return Json(new { success = false, message = "Không thể lưu phiếu chuyển kho. Vui lòng kiểm tra dữ liệu và thử lại." });
            }

            return Json(new { success = true, url = Url.Action("ChuyenKho", new { id }) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CreateWarehouse(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 150)
                return Json(new { success = false, message = "Tên kho là bắt buộc và tối đa 150 ký tự." });

            if (db.Warehouses.Any(w => w.name == name))
                return Json(new { success = false, message = "Tên kho đã tồn tại." });

            var warehouse = new Warehouse { name = name };
            db.Warehouses.Add(warehouse);
            try
            {
                db.SaveChanges();
                return Json(new { success = true, id = warehouse.id, name = warehouse.name });
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
            {
                return Json(new { success = false, message = "Tên kho đã tồn tại." });
            }
        }

        public class ImportItemDTO
        {
            public string ingredient_id { get; set; }
            public decimal quantity { get; set; }
            public decimal unit_price { get; set; }
        }

        // 4. API LƯU PHIẾU NHẬP KHO (CHỈ TẠO PHIẾU PENDING - KHÔNG CỘNG KHO Ở ĐÂY)
        [HttpPost]
        public JsonResult SavePurchaseOrder(string supplierId, int? warehouseId, decimal discount, decimal shippingFee, List<ImportItemDTO> items)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId))
                return Json(new { success = false, message = "Vui lòng đăng nhập để lập phiếu nhập kho." });
            if (string.IsNullOrWhiteSpace(supplierId))
                return Json(new { success = false, message = "Vui lòng chọn nhà cung cấp." });
            if (items == null || items.Count == 0 || items.Count > 200)
                return Json(new { success = false, message = "Phiếu nhập cần có từ 1 đến 200 dòng nguyên liệu." });
            if (discount < 0)
                return Json(new { success = false, message = "Chiết khấu không được âm." });
            if (shippingFee < 0 || shippingFee > 9999999999m)
                return Json(new { success = false, message = "Phí vận chuyển phải từ 0 đến 9.999.999.999 đồng." });

            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                if (item == null || string.IsNullOrWhiteSpace(item.ingredient_id))
                    return Json(new { success = false, message = $"Dòng {index + 1} · Vui lòng chọn nguyên liệu." });
                if (item.quantity <= 0 || item.quantity > 99999999m || decimal.Round(item.quantity, 3) != item.quantity)
                    return Json(new { success = false, message = $"Dòng {index + 1} · Số lượng phải lớn hơn 0, tối đa 99.999.999 và có tối đa 3 chữ số thập phân." });
                if (item.unit_price > 9999999999m || !OrderRules.ValidPrice(item.unit_price))
                    return Json(new { success = false, message = $"Dòng {index + 1} · Đơn giá phải từ 0 đến 9.999.999.999 đồng và có tối đa 2 chữ số thập phân." });
            }

            supplierId = supplierId.Trim();
            if (!db.Suppliers.Any(s => s.supplier_id == supplierId && (s.status == "Active" || s.status == null || s.status == "")))
                return Json(new { success = false, message = "Nhà cung cấp không hoạt động." });
            if (!warehouseId.HasValue || !db.Warehouses.Any(w => w.id == warehouseId.Value))
                return Json(new { success = false, message = "Vui lòng chọn kho nhập hợp lệ." });

            var ingredientIds = items.Select(i => i.ingredient_id.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var ingredientCount = db.Ingredients.Count(i => ingredientIds.Contains(i.ingredient_id.Trim()) &&
                (i.status == "Active" || i.status == null || i.status == ""));
            if (ingredientCount != ingredientIds.Length)
                return Json(new { success = false, message = "Có nguyên liệu không hợp lệ hoặc đã ngừng sử dụng." });

            var subtotal = items.Sum(i => i.quantity * i.unit_price);
            if (discount > subtotal || subtotal - discount + shippingFee > 9999999999m)
                return Json(new { success = false, message = "Giảm giá hoặc giá trị phiếu không hợp lệ." });

            var poId = OrderRules.NewId("PO");
            db.PurchaseOrders.Add(new PurchaseOrder
            {
                po_id = poId, supplier_id = supplierId, user_id = userId, total_amount = subtotal - discount + shippingFee,
                warehouse_id = warehouseId.Value, status = "Pending", created_at = DateTime.Now
            });
            foreach (var item in items)
            {
                db.PurchaseOrderDetails.Add(new PurchaseOrderDetail
                {
                    po_detail_id = OrderRules.NewId("POD"), po_id = poId, ingredient_id = item.ingredient_id.Trim(),
                    quantity = item.quantity, unit_price = item.unit_price
                });
            }
            try
            {
                db.SaveChanges();
                return Json(new { success = true, poId, message = "Đã tạo phiếu chờ nhập kho." });
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể lưu phiếu nhập. Vui lòng thử lại." });
            }
        }

        // 5. API LẤY CHI TIẾT 1 PHIẾU NHẬP ĐỂ XEM / IN
        [HttpGet]
        public JsonResult GetPurchaseOrderDetail(string poId)
        {
            try
            {
                if (string.IsNullOrEmpty(poId)) return Json(new { success = false, message = "Mã phiếu không hợp lệ." }, JsonRequestBehavior.AllowGet);

                poId = poId.Trim();
                var po = db.PurchaseOrders
                    .Include(p => p.Supplier)
                    .Include(p => p.User)
                    .Include(p => p.PurchaseOrderDetails.Select(d => d.Ingredient))
                    .FirstOrDefault(p => p.po_id == poId);

                if (po == null) return Json(new { success = false, message = "Không tìm thấy phiếu." }, JsonRequestBehavior.AllowGet);

                var warehouseName = po.warehouse_id.HasValue
                    ? db.Warehouses.Where(w => w.id == po.warehouse_id.Value).Select(w => w.name).FirstOrDefault()
                    : null;
                var items = po.PurchaseOrderDetails.OrderBy(d => d.ingredient_id).ThenBy(d => d.po_detail_id).Select((d, idx) => new
                {
                    stt = idx + 1,
                    pod_id = d.po_detail_id.Trim(),
                    batch_no = d.batch_no,
                    expiry_date = d.expiry_date?.ToString("yyyy-MM-dd"),
                    ingredient_id = d.ingredient_id.Trim(),
                    ingredient_name = d.Ingredient != null ? d.Ingredient.name : "N/A",
                    unit = d.Ingredient != null ? d.Ingredient.unit : "",
                    quantity = d.quantity,
                    unit_price = d.unit_price,
                    total_line = d.quantity * d.unit_price
                }).ToList();

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        po_id = po.po_id.Trim(),
                        supplier_name = po.Supplier != null ? po.Supplier.supplier_name : "N/A",
                        warehouse_name = warehouseName,
                        staff_name = po.User != null ? po.User.full_name : "Thủ kho",
                        created_at = po.created_at.ToString("dd/MM/yyyy HH:mm"),
                        status = po.status,
                        total_amount = po.total_amount,
                        items = items
                    }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult CancelPurchaseOrder(string poId)
        {
            if (string.IsNullOrWhiteSpace(poId)) return Json(new { success = false, message = "Mã phiếu không hợp lệ." });
            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.PurchaseOrders SET status = 'Cancelled' WHERE po_id = @p0 AND status = 'Pending'", poId.Trim());
            return updated == 1
                ? Json(new { success = true, message = "Đã hủy phiếu nhập." })
                : Json(new { success = false, message = "Chỉ có thể hủy phiếu đang chờ." });
        }

        private string GenerateNextPoId()
        {
            var existingIds = db.PurchaseOrders.Select(p => p.po_id).ToList();
            int max = 0;
            foreach (var raw in existingIds)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string s = raw.Trim();
                if (s.StartsWith("PO", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(s.Substring(2), out int num))
                    {
                        if (num > max) max = num;
                    }
                }
            }
            return "PO" + (max + 1).ToString("D3");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }


        private string GenerateNextPoDetailId()
        {
            var existingIds = db.PurchaseOrderDetails.Select(d => d.po_detail_id).ToList();
            int max = 0;
            foreach (var raw in existingIds)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string s = raw.Trim();
                if (s.StartsWith("POD", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(s.Substring(3), out int num))
                    {
                        if (num > max) max = num;
                    }
                }
            }
            return "POD" + (max + 1).ToString("D3"); // Tạo ra POD001, POD002
        }

        public class ConfirmItemDTO
        {
            public string pod_id { get; set; }
            public string batch_no { get; set; }
            public DateTime? expiry_date { get; set; }
        }

        public class ConfirmRequestDTO
        {
            public string poId { get; set; }
            public List<ConfirmItemDTO> items { get; set; }
        }

        [HttpPost]
        public JsonResult ConfirmImportWithBatch(ConfirmRequestDTO request)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId) || request == null || string.IsNullOrWhiteSpace(request.poId) ||
                request.items == null || request.items.Count == 0 || request.items.Count > 200 ||
                request.items.Any(item => item == null || string.IsNullOrWhiteSpace(item.pod_id) ||
                    string.IsNullOrWhiteSpace(item.batch_no) || item.batch_no.Trim().Length > 80 ||
                    !item.expiry_date.HasValue || item.expiry_date.Value.Date < DateTime.Today))
                return Json(new { success = false, message = "Mỗi nguyên liệu cần có mã lô và hạn sử dụng hợp lệ." });

            if (request.items.Any(item => Regex.IsMatch(item.batch_no.Trim(), @"\A-[0-9]+(?:[.,][0-9]+)?\z")))
                return Json(new { success = false, message = "Mã lô không được chỉ là số âm. Vui lòng nhập mã lô trên bao bì nhà cung cấp." });

            var ids = new HashSet<string>(request.items.Select(i => i.pod_id.Trim()), StringComparer.OrdinalIgnoreCase);
            if (ids.Count != request.items.Count)
                return Json(new { success = false, message = "Dòng nguyên liệu bị trùng." });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    WarehouseStockService.LockOrderStock(db);
                    var po = db.PurchaseOrders.SqlQuery(
                        "SELECT * FROM dbo.PurchaseOrders WITH (UPDLOCK, HOLDLOCK) WHERE po_id = @p0", request.poId.Trim()).SingleOrDefault();
                    if (po == null || po.status != "Pending")
                        throw new InvalidOperationException("Phiếu không tồn tại hoặc đã được xử lý.");
                    if (!po.warehouse_id.HasValue || !db.Warehouses.Any(w => w.id == po.warehouse_id.Value))
                        throw new InvalidOperationException("Phiếu nhập chưa có kho hợp lệ.");

                    var details = db.PurchaseOrderDetails.Where(d => d.po_id == po.po_id).ToList();
                    if (!ids.SetEquals(details.Select(d => d.po_detail_id.Trim())))
                        throw new InvalidOperationException("Danh sách lô không khớp các dòng trên phiếu.");

                    var ingredientIds = details.Select(d => d.ingredient_id.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                    var ingredients = db.Ingredients
                        .Where(i => ingredientIds.Contains(i.ingredient_id.Trim()))
                        .ToList()
                        .ToDictionary(i => i.ingredient_id.Trim(), StringComparer.OrdinalIgnoreCase);
                    if (ingredients.Count != ingredientIds.Length)
                        throw new InvalidOperationException("Có nguyên liệu trên phiếu không còn tồn tại.");

                    var lots = request.items.ToDictionary(i => i.pod_id.Trim(), StringComparer.OrdinalIgnoreCase);
                    foreach (var detail in details.OrderBy(d => d.ingredient_id))
                    {
                        var lot = lots[detail.po_detail_id.Trim()];
                        var batch = lot.batch_no.Trim();
                        var expiry = lot.expiry_date.Value.Date;
                        var duplicateBatchCount = db.Database.SqlQuery<int>(
                            "SELECT COUNT(*) FROM dbo.WarehouseIngredientLots WITH (UPDLOCK, HOLDLOCK) " +
                            "WHERE warehouse_id = @p0 AND ingredient_id = @p1 AND batch_no = @p2 AND expiry_date = @p3",
                            po.warehouse_id.Value, detail.ingredient_id.Trim(), batch, expiry).Single();
                        if (duplicateBatchCount > 0)
                            throw new InvalidOperationException(
                                "Mã lô '" + batch + "' đã tồn tại cho nguyên liệu này tại kho với cùng hạn sử dụng.");

                        detail.batch_no = batch;
                        detail.expiry_date = expiry;
                        ingredients[detail.ingredient_id.Trim()].issue_warehouse_id = po.warehouse_id.Value;
                        var lotId = WarehouseStockService.ReceiveStock(db, po.warehouse_id.Value, detail);
                        WarehouseStockService.RecordTransaction(db, OrderRules.NewId("TX"), detail.ingredient_id,
                            po.warehouse_id.Value, detail.quantity, "IN", detail.po_detail_id, null,
                            "Xác nhận nhập kho phiếu " + po.po_id.Trim(), userId, DateTime.Now, lotId);
                    }

                    po.status = "Completed";
                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, message = "Đã lưu mã lô, hạn sử dụng, cập nhật tồn kho và kho xuất pha chế theo kho nhập." });
                }
                catch (InvalidOperationException ex) { return Json(new { success = false, message = ex.Message }); }
                catch (Exception ex) when (ex is DbUpdateException || ex is SqlException)
                {
                    return Json(new { success = false, message = "Không thể xác nhận phiếu. Vui lòng thử lại." });
                }
            }
        }

    }
}
