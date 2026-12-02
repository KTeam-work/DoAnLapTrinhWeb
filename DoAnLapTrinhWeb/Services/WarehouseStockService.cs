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

        // All order writes that reserve or consume stock hold this lock until commit or rollback.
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

        internal static Dictionary<string, decimal> GetSellableIssueStock(QUANLYBANTRASUAEntities db)
        {
            return db.Database.SqlQuery<WarehouseStockRow>(
                "SELECT RTRIM(i.ingredient_id) AS ingredient_id, " +
                "COALESCE(s.quantity_in_stock, 0) - COALESCE(holds.reserved, 0) AS quantity_in_stock " +
                "FROM dbo.Ingredients i LEFT JOIN dbo.WarehouseIngredientStocks s " +
                "ON s.ingredient_id = i.ingredient_id AND s.warehouse_id = COALESCE(i.issue_warehouse_id, @p0) " +
                ActiveReservations + ") holds", GetMainWarehouseId(db))
                .ToDictionary(row => row.ingredient_id, row => row.quantity_in_stock, StringComparer.OrdinalIgnoreCase);
        }

        internal static Dictionary<string, decimal> GetSellableStock(QUANLYBANTRASUAEntities db, int warehouseId, string orderId)
        {
            return db.Database.SqlQuery<WarehouseStockRow>(
                "SELECT RTRIM(s.ingredient_id) AS ingredient_id, " +
                "s.quantity_in_stock - COALESCE(holds.reserved, 0) AS quantity_in_stock " +
                "FROM dbo.WarehouseIngredientStocks s " + ActiveReservations + "AND r.order_id <> @p1) holds " +
                "WHERE s.warehouse_id = @p0", warehouseId, orderId)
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

        internal static void ReceiveStock(QUANLYBANTRASUAEntities db, int warehouseId, string ingredientId, decimal quantity)
        {
            IncreaseWarehouseStock(db, warehouseId, ingredientId, quantity);
            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.Ingredients SET quantity_in_stock = quantity_in_stock + @p0 WHERE ingredient_id = @p1",
                quantity, ingredientId.Trim());
            if (updated != 1)
                throw new InvalidOperationException("Nguyên liệu nhập kho không còn tồn tại.");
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
            string reason, string userId, DateTime createdAt)
        {
            db.InventoryTransactions.Add(new InventoryTransaction
            {
                transaction_id = transactionId, ingredient_id = ingredientId.Trim(), warehouse_id = warehouseId,
                quantity = quantity, type = type, po_detail_id = purchaseOrderDetailId, order_detail_id = orderDetailId,
                reason = reason, created_by = userId, created_at = createdAt
            });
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
