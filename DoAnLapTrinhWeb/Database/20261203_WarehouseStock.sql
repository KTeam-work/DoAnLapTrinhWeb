SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Warehouses', N'U') IS NULL
BEGIN
    EXEC(N'CREATE TABLE dbo.Warehouses (
        id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Warehouses PRIMARY KEY,
        name nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT UQ_Warehouses_Name UNIQUE
    )');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Warehouses WHERE name = N'Kho Chính - Trụ sở Quận 1')
    INSERT dbo.Warehouses (name) VALUES (N'Kho Chính - Trụ sở Quận 1');

DECLARE @MainWarehouseId int =
    (SELECT TOP (1) id FROM dbo.Warehouses WHERE name = N'Kho Chính - Trụ sở Quận 1' ORDER BY id);

IF COL_LENGTH(N'dbo.PurchaseOrders', N'warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.PurchaseOrders ADD warehouse_id int NULL');

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PurchaseOrders_Warehouses')
    EXEC(N'ALTER TABLE dbo.PurchaseOrders ADD CONSTRAINT FK_PurchaseOrders_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id)');

EXEC sys.sp_executesql
    N'UPDATE dbo.PurchaseOrders SET warehouse_id = @warehouseId WHERE warehouse_id IS NULL AND status = ''Pending''',
    N'@warehouseId int', @MainWarehouseId;

IF COL_LENGTH(N'dbo.Orders', N'warehouse_id') IS NULL
BEGIN
    DECLARE @AddOrderWarehouseSql nvarchar(max) =
        N'ALTER TABLE dbo.Orders ADD warehouse_id int NOT NULL CONSTRAINT DF_Orders_WarehouseId DEFAULT (' +
        CONVERT(nvarchar(12), @MainWarehouseId) + N') WITH VALUES';
    EXEC(@AddOrderWarehouseSql);
END
ELSE
BEGIN
    EXEC sys.sp_executesql
        N'UPDATE dbo.Orders SET warehouse_id = @warehouseId WHERE warehouse_id IS NULL',
        N'@warehouseId int', @MainWarehouseId;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Orders') AND name = N'warehouse_id' AND is_nullable = 1)
        EXEC(N'ALTER TABLE dbo.Orders ALTER COLUMN warehouse_id int NOT NULL');

    IF NOT EXISTS (
        SELECT 1 FROM sys.default_constraints dc
        INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
        WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Orders') AND c.name = N'warehouse_id')
    BEGIN
        DECLARE @AddOrderWarehouseDefaultSql nvarchar(max) =
            N'ALTER TABLE dbo.Orders ADD CONSTRAINT DF_Orders_WarehouseId DEFAULT (' +
            CONVERT(nvarchar(12), @MainWarehouseId) + N') FOR warehouse_id';
        EXEC(@AddOrderWarehouseDefaultSql);
    END;
END;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_Warehouses')
    EXEC(N'ALTER TABLE dbo.Orders ADD CONSTRAINT FK_Orders_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id)');

IF OBJECT_ID(N'dbo.WarehouseIngredientStocks', N'U') IS NULL
BEGIN
    EXEC(N'CREATE TABLE dbo.WarehouseIngredientStocks (
        warehouse_id int NOT NULL,
        ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        quantity_in_stock decimal(12, 3) NOT NULL CONSTRAINT DF_WarehouseIngredientStocks_Quantity DEFAULT (0),
        CONSTRAINT PK_WarehouseIngredientStocks PRIMARY KEY (warehouse_id, ingredient_id),
        CONSTRAINT CK_WarehouseIngredientStocks_Quantity CHECK (quantity_in_stock >= 0),
        CONSTRAINT FK_WarehouseIngredientStocks_Warehouses FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id),
        CONSTRAINT FK_WarehouseIngredientStocks_Ingredients FOREIGN KEY (ingredient_id) REFERENCES dbo.Ingredients (ingredient_id)
    )');

    EXEC sys.sp_executesql
        N'INSERT dbo.WarehouseIngredientStocks (warehouse_id, ingredient_id, quantity_in_stock)
          SELECT @warehouseId, ingredient_id, quantity_in_stock FROM dbo.Ingredients WHERE quantity_in_stock > 0',
        N'@warehouseId int', @MainWarehouseId;
END;

IF COL_LENGTH(N'dbo.InventoryTransactions', N'warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.InventoryTransactions ADD warehouse_id int NULL');

EXEC sys.sp_executesql
    N'UPDATE tx SET warehouse_id = COALESCE(po.warehouse_id, @warehouseId)
      FROM dbo.InventoryTransactions tx
      LEFT JOIN dbo.PurchaseOrderDetails detail ON detail.po_detail_id = tx.po_detail_id
      LEFT JOIN dbo.PurchaseOrders po ON po.po_id = detail.po_id
      WHERE tx.warehouse_id IS NULL',
    N'@warehouseId int', @MainWarehouseId;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_InventoryTransactions_Warehouses')
    EXEC(N'ALTER TABLE dbo.InventoryTransactions ADD CONSTRAINT FK_InventoryTransactions_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id)');

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.InventoryTransactions') AND name = N'warehouse_id' AND is_nullable = 1)
    EXEC(N'ALTER TABLE dbo.InventoryTransactions ALTER COLUMN warehouse_id int NOT NULL');

COMMIT TRANSACTION;
GO
