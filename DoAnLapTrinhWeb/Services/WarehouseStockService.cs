using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DoAnLapTrinhWeb.Services
{
    internal static class WarehouseStockService
    {
        internal const string MainWarehouseName = "Kho Chính - Trụ sở Quận 1";

        internal static int GetMainWarehouseId(QUANLYBANTRASUAEntities db)
        {
            var warehouseId = db.Warehouses
                .Where(w => w.name == MainWarehouseName)
                .Select(w => (int?)w.id)
                .FirstOrDefault();
            if (!warehouseId.HasValue)
                throw new InvalidOperationException("Chưa có kho chính. Vui lòng chạy cập nhật cơ sở dữ liệu kho.");
            return warehouseId.Value;
        }

        internal static Dictionary<string, decimal> GetStockByWarehouse(QUANLYBANTRASUAEntities db, int warehouseId)
        {
            return db.Database.SqlQuery<WarehouseStockRow>(
                "SELECT RTRIM(ingredient_id) AS ingredient_id, quantity_in_stock " +
                "FROM dbo.WarehouseIngredientStocks WHERE warehouse_id = @p0", warehouseId)
                .ToDictionary(row => row.ingredient_id.Trim(), row => row.quantity_in_stock, StringComparer.OrdinalIgnoreCase);
        }

        internal static Dictionary<string, decimal> GetIssueStock(QUANLYBANTRASUAEntities db)
        {
            return db.Database.SqlQuery<WarehouseStockRow>(
                "SELECT RTRIM(i.ingredient_id) AS ingredient_id, COALESCE(s.quantity_in_stock, 0) AS quantity_in_stock " +
                "FROM dbo.Ingredients i LEFT JOIN dbo.WarehouseIngredientStocks s " +
                "ON s.ingredient_id = i.ingredient_id AND s.warehouse_id = COALESCE(i.issue_warehouse_id, @p0)",
                GetMainWarehouseId(db))
                .ToDictionary(row => row.ingredient_id, row => row.quantity_in_stock, StringComparer.OrdinalIgnoreCase);
        }

        // Stock writes and reservations hold this lock until commit or rollback.
        internal static void LockOrderStock(QUANLYBANTRASUAEntities db)
        {
            var result = db.Database.SqlQuery<int>(
                "DECLARE @result int; EXEC @result = sys.sp_getapplock " +
                "@Resource = 'LumiTea.OrderStock', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000; " +
                "SELECT @result").Single();
            if (result < 0)
                throw new InvalidOperationException("Kho đang xử lý đơn khác. Vui lòng thử lại.");
        }

        private const string ActiveReservations =
            "OUTER APPLY (SELECT CAST(SUM(r.quantity) AS decimal(16,3)) AS reserved FROM dbo.OrderStockReservations r " +
            "WHERE r.warehouse_id = s.warehouse_id AND r.ingredient_id = s.ingredient_id " +
            "AND (r.expires_at_utc IS NULL OR r.expires_at_utc > SYSUTCDATETIME()) ";

        private static string AvailableLots(string dateParameter) =>
            "OUTER APPLY (SELECT CAST(SUM(l.quantity_remaining) AS decimal(16,3)) AS quantity " +
            "FROM dbo.WarehouseIngredientLots l WHERE l.warehouse_id = s.warehouse_id " +
            "AND l.ingredient_id = s.ingredient_id AND l.expiry_date >= " + dateParameter + ") lots ";

        internal static Dictionary<string, decimal> GetSellableIssueStock(QUANLYBANTRASUAEntities db)
        {
            return db.Database.SqlQuery<WarehouseStockRow>(
                "SELECT RTRIM(i.ingredient_id) AS ingredient_id, " +
                "COALESCE(lots.quantity, 0) - COALESCE(holds.reserved, 0) AS quantity_in_stock " +
                "FROM dbo.Ingredients i LEFT JOIN dbo.WarehouseIngredientStocks s " +
                "ON s.ingredient_id = i.ingredient_id AND s.warehouse_id = COALESCE(i.issue_warehouse_id, @p0) " +
                AvailableLots("@p1") + ActiveReservations + ") holds", GetMainWarehouseId(db), DateTime.Today)
                .ToDictionary(row => row.ingredient_id, row => row.quantity_in_stock, StringComparer.OrdinalIgnoreCase);
        }

        internal static Dictionary<string, decimal> GetSellableStock(QUANLYBANTRASUAEntities db, int warehouseId, string orderId, DateTime today)
        {
            return db.Database.SqlQuery<WarehouseStockRow>(
                "SELECT RTRIM(s.ingredient_id) AS ingredient_id, " +
                "COALESCE(lots.quantity, 0) - COALESCE(holds.reserved, 0) AS quantity_in_stock " +
                "FROM dbo.WarehouseIngredientStocks s " + AvailableLots("@p2") + ActiveReservations + "AND r.order_id <> @p1) holds " +
                "WHERE s.warehouse_id = @p0", warehouseId, orderId, today)
                .ToDictionary(row => row.ingredient_id, row => row.quantity_in_stock, StringComparer.OrdinalIgnoreCase);
        }

        internal static void IncreaseWarehouseStock(QUANLYBANTRASUAEntities db, int warehouseId, string ingredientId, decimal quantity)
        {
            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.WarehouseIngredientStocks WITH (UPDLOCK, HOLDLOCK) " +
                "SET quantity_in_stock = quantity_in_stock + @p0 " +
                "WHERE warehouse_id = @p1 AND ingredient_id = @p2",
                quantity, warehouseId, ingredientId.Trim());
            if (updated == 0)
            {
                db.Database.ExecuteSqlCommand(
                    "INSERT INTO dbo.WarehouseIngredientStocks (warehouse_id, ingredient_id, quantity_in_stock) " +
                    "VALUES (@p0, @p1, @p2)",
                    warehouseId, ingredientId.Trim(), quantity);
            }
        }

        internal static int AddLot(QUANLYBANTRASUAEntities db, int warehouseId, string ingredientId, decimal quantity,
            string purchaseDetailId = null, string batch = null, DateTime? expiry = null)
        {
            return db.Database.SqlQuery<int>(
                "INSERT dbo.WarehouseIngredientLots (warehouse_id, ingredient_id, quantity_remaining, po_detail_id, batch_no, expiry_date) " +
                "OUTPUT inserted.lot_id VALUES (@p0, @p1, @p2, @p3, @p4, @p5)", warehouseId, ingredientId.Trim(), quantity,
                (object)purchaseDetailId ?? DBNull.Value, (object)batch ?? DBNull.Value, (object)expiry ?? DBNull.Value).Single();
        }

        internal static int ReceiveStock(QUANLYBANTRASUAEntities db, int warehouseId, PurchaseOrderDetail detail)
        {
            IncreaseWarehouseStock(db, warehouseId, detail.ingredient_id, detail.quantity);
            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.Ingredients SET quantity_in_stock = quantity_in_stock + @p0 WHERE ingredient_id = @p1",
                detail.quantity, detail.ingredient_id.Trim());
            if (updated != 1)
                throw new InvalidOperationException("Nguyên liệu nhập kho không còn tồn tại.");

            return AddLot(db, warehouseId, detail.ingredient_id, detail.quantity, detail.po_detail_id, detail.batch_no, detail.expiry_date);
        }

        internal static void VerifyOpeningLot(QUANLYBANTRASUAEntities db, int lotId, decimal quantity, string batch,
            DateTime expiry, string actor)
        {
            if (db.Database.SqlQuery<int>(
                "SELECT COUNT(*) FROM dbo.WarehouseIngredientLots WHERE source_lot_id = @p0 AND batch_no = @p1 AND expiry_date = @p2",
                lotId, batch, expiry).Single() > 0)
                throw new InvalidOperationException("Mã lô và hạn dùng này đã được xác nhận cho phần tồn kho này.");

            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.WarehouseIngredientLots SET quantity_remaining = quantity_remaining - @p1 " +
                "WHERE lot_id = @p0 AND expiry_date IS NULL AND quantity_remaining >= @p1", lotId, quantity);
            if (updated != 1)
                throw new InvalidOperationException("Lô chưa xác định không còn đủ số lượng. Vui lòng kiểm tra tồn kho.");

            db.Database.ExecuteSqlCommand(
                "INSERT dbo.WarehouseIngredientLots (warehouse_id, ingredient_id, source_lot_id, quantity_remaining, batch_no, expiry_date, verified_by) " +
                "SELECT warehouse_id, ingredient_id, lot_id, @p1, @p2, @p3, @p4 FROM dbo.WarehouseIngredientLots WHERE lot_id = @p0",
                lotId, quantity, batch, expiry, actor);
        }

        internal static StockDeduction TryDecreaseStock(QUANLYBANTRASUAEntities db, int warehouseId, string ingredientId, decimal quantity)
        {
            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.WarehouseIngredientStocks WITH (UPDLOCK, ROWLOCK) " +
                "SET quantity_in_stock = quantity_in_stock - @p0 " +
                "WHERE warehouse_id = @p1 AND ingredient_id = @p2 AND quantity_in_stock >= @p0",
                quantity, warehouseId, ingredientId.Trim());
            if (updated != 1)
                return null;

            var total = db.Database.SqlQuery<StockDeduction>(
                "UPDATE dbo.Ingredients WITH (UPDLOCK, ROWLOCK) " +
                "SET quantity_in_stock = quantity_in_stock - @p0 " +
                "OUTPUT inserted.quantity_in_stock AS Remaining, " +
                "CAST(CASE WHEN deleted.quantity_in_stock > inserted.min_threshold AND " +
                "inserted.quantity_in_stock <= inserted.min_threshold THEN 1 ELSE 0 END AS bit) AS CrossedThreshold " +
                "WHERE ingredient_id = @p1 AND status = 'Active' AND quantity_in_stock >= @p0",
                quantity, ingredientId.Trim()).SingleOrDefault();
            if (total == null)
                throw new InvalidOperationException("Tồn kho tổng không khớp với tồn kho theo kho. Giao dịch đã bị hủy.");
            return total;
        }

        internal static void RecordTransaction(QUANLYBANTRASUAEntities db, string transactionId, string ingredientId,
            int warehouseId, decimal quantity, string type, string purchaseOrderDetailId, string orderDetailId,
            string reason, string userId, DateTime createdAt, int? lotId = null)
        {
            db.InventoryTransactions.Add(new InventoryTransaction
            {
                transaction_id = transactionId, ingredient_id = ingredientId.Trim(), warehouse_id = warehouseId,
                quantity = quantity, type = type, po_detail_id = purchaseOrderDetailId, order_detail_id = orderDetailId,
                reason = reason, created_by = userId, created_at = createdAt, lot_id = lotId
            });
        }

        internal static void IssueLots(QUANLYBANTRASUAEntities db, IEnumerable<InventoryTransaction> movements,
            string actor, DateTime createdAt)
        {
            var first = movements.First();
            var lots = db.Database.SqlQuery<AvailableLot>(
                "SELECT lot_id AS Id, quantity_remaining AS Remaining FROM dbo.WarehouseIngredientLots " +
                "WHERE warehouse_id = @p0 AND ingredient_id = @p1 AND expiry_date >= @p2 AND quantity_remaining > 0 " +
                "ORDER BY expiry_date, lot_id", first.warehouse_id, first.ingredient_id.Trim(), createdAt.Date).ToList();

            var index = 0;
            foreach (var movement in movements)
            {
                var remaining = movement.quantity;
                while (remaining > 0 && index < lots.Count)
                {
                    var lot = lots[index];
                    var quantity = Math.Min(remaining, lot.Remaining);
                    var updated = db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.WarehouseIngredientLots SET quantity_remaining = quantity_remaining - @p1 " +
                        "WHERE lot_id = @p0 AND quantity_remaining >= @p1", lot.Id, quantity);
                    if (updated != 1)
                        throw new InvalidOperationException("Tồn theo lô vừa thay đổi. Vui lòng thử lại.");

                    var transactionId = remaining == movement.quantity ? movement.transaction_id : OrderRules.NewId("TX");
                    RecordTransaction(db, transactionId, movement.ingredient_id, movement.warehouse_id, quantity, "OUT",
                        null, movement.order_detail_id, movement.reason, actor, createdAt, lot.Id);
                    remaining -= quantity;
                    lot.Remaining -= quantity;
                    if (lot.Remaining == 0) index++;
                }

                if (remaining > 0)
                    throw new InvalidOperationException($"Không đủ nguyên liệu {movement.Ingredient.name} còn hạn để pha chế.");
            }
        }

        private sealed class AvailableLot
        {
            public int Id { get; set; }
            public decimal Remaining { get; set; }
        }

        internal sealed class StockDeduction
        {
            public decimal Remaining { get; set; }
            public bool CrossedThreshold { get; set; }
        }

        internal sealed class WarehouseStockRow
        {
            public string ingredient_id { get; set; }
            public decimal quantity_in_stock { get; set; }
        }
    }
}
