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

        internal static int RecipeIssueWarehouseId(Recipe recipe, int defaultWarehouseId) =>
            recipe.issue_warehouse_id ?? recipe.Ingredient?.issue_warehouse_id ?? defaultWarehouseId;

        internal static ILookup<string, WarehouseStockLocation> GetStockLocations(QUANLYBANTRASUAEntities db, bool includeEmpty = false)
        {
            return db.Database.SqlQuery<WarehouseStockLocation>(
                "SELECT RTRIM(ingredient_id) AS ingredient_id, warehouse_id, quantity_in_stock " +
                "FROM dbo.WarehouseIngredientStocks " + (includeEmpty ? "" : "WHERE quantity_in_stock > 0"))
                .ToLookup(row => row.ingredient_id, StringComparer.OrdinalIgnoreCase);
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

        internal static ILookup<string, WarehouseStockLocation> GetSellableStockLocations(QUANLYBANTRASUAEntities db)
        {
            return db.Database.SqlQuery<WarehouseStockLocation>(
                "SELECT RTRIM(s.ingredient_id) AS ingredient_id, s.warehouse_id, " +
                "COALESCE(lots.quantity, 0) - COALESCE(holds.reserved, 0) AS quantity_in_stock " +
                "FROM dbo.WarehouseIngredientStocks s " + AvailableLots("@p0") + ActiveReservations + ") holds", DateTime.Today)
                .ToLookup(row => row.ingredient_id, StringComparer.OrdinalIgnoreCase);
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
            if (!TryDecreaseWarehouseStock(db, warehouseId, ingredientId, quantity))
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

        private static bool TryDecreaseWarehouseStock(QUANLYBANTRASUAEntities db, int warehouseId, string ingredientId, decimal quantity) =>
            db.Database.ExecuteSqlCommand(
                "UPDATE dbo.WarehouseIngredientStocks WITH (UPDLOCK, ROWLOCK) " +
                "SET quantity_in_stock = quantity_in_stock - @p0 " +
                "WHERE warehouse_id = @p1 AND ingredient_id = @p2 AND quantity_in_stock >= @p0",
                quantity, warehouseId, ingredientId.Trim()) == 1;

        internal static List<WarehouseTransferLot> GetTransferLots(QUANLYBANTRASUAEntities db, int warehouseId, DateTime today) =>
            db.Database.SqlQuery<WarehouseTransferLot>(
                "SELECT l.lot_id AS Id, RTRIM(i.ingredient_id) AS IngredientId, i.name AS Ingredient, i.unit AS Unit, " +
                "l.batch_no AS Batch, l.expiry_date AS Expiry, l.quantity_remaining AS Quantity " +
                "FROM dbo.WarehouseIngredientLots l JOIN dbo.Ingredients i ON i.ingredient_id = l.ingredient_id " +
                "WHERE l.warehouse_id = @p0 AND l.expiry_date >= @p1 AND l.quantity_remaining > 0 " +
                "ORDER BY i.name, l.expiry_date, l.lot_id", warehouseId, today).ToList();

        // The caller holds the stock lock and database transaction for the entire transfer.
        internal static int TransferStock(QUANLYBANTRASUAEntities db, Guid id, int source, int destination,
            Dictionary<int, decimal> quantities, string note, string actor, DateTime now)
        {
            var lots = GetTransferLots(db, source, now.Date).Where(l => quantities.ContainsKey(l.Id)).ToList();
            if (lots.Count != quantities.Count || lots.Any(l => quantities[l.Id] > l.Quantity))
                throw new InvalidOperationException("Có lô không còn đủ tồn hoặc không còn đủ điều kiện chuyển. Vui lòng kiểm tra lại.");

            var available = GetSellableStock(db, source, "", now.Date);
            foreach (var group in lots.GroupBy(l => l.IngredientId))
            {
                var quantity = group.Sum(l => quantities[l.Id]);
                if (!available.TryGetValue(group.Key, out var free) || quantity > free ||
                    !TryDecreaseWarehouseStock(db, source, group.Key, quantity))
                    throw new InvalidOperationException($"Tồn có thể chuyển của {group.First().Ingredient} không đủ. Hàng đã giữ cho đơn không được chuyển.");

                IncreaseWarehouseStock(db, destination, group.Key, quantity);
            }

            var number = db.Database.SqlQuery<int>(
                "INSERT dbo.WarehouseTransfers (transfer_id, source_warehouse_id, destination_warehouse_id, created_by, created_at, note) " +
                "OUTPUT inserted.transfer_number VALUES (@p0, @p1, @p2, @p3, @p4, @p5)",
                id, source, destination, actor, now, (object)note ?? DBNull.Value).Single();

            foreach (var lot in lots)
            {
                var quantity = quantities[lot.Id];
                var updated = db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.WarehouseIngredientLots SET quantity_remaining = quantity_remaining - @p0 " +
                    "WHERE lot_id = @p1 AND warehouse_id = @p2 AND quantity_remaining >= @p0", quantity, lot.Id, source);
                if (updated != 1)
                    throw new InvalidOperationException("Tồn theo lô vừa thay đổi. Vui lòng thử lại.");

                var destinationLot = AddLot(db, destination, lot.IngredientId, quantity, batch: lot.Batch, expiry: lot.Expiry);
                db.Database.ExecuteSqlCommand(
                    "INSERT dbo.WarehouseTransferLines (transfer_id, source_lot_id, destination_lot_id, quantity) VALUES (@p0, @p1, @p2, @p3)",
                    id, lot.Id, destinationLot, quantity);

                var reference = $"phiếu chuyển kho CK{number:D6}";
                RecordTransaction(db, OrderRules.NewId("TX"), lot.IngredientId, source, quantity, "OUT",
                    null, null, "Xuất theo " + reference, actor, now, lot.Id);
                RecordTransaction(db, OrderRules.NewId("TX"), lot.IngredientId, destination, quantity, "IN",
                    null, null, "Nhập theo " + reference, actor, now, destinationLot);
            }

            db.SaveChanges();
            return number;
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

        internal sealed class WarehouseStockLocation
        {
            public string ingredient_id { get; set; }
            public int warehouse_id { get; set; }
            public decimal quantity_in_stock { get; set; }
        }
    }
}
