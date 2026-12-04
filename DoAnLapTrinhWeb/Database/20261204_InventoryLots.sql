SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.WarehouseIngredientLots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseIngredientLots (
        lot_id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_WarehouseIngredientLots PRIMARY KEY,
        warehouse_id int NOT NULL,
        ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        po_detail_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
        source_lot_id int NULL,
        batch_no nvarchar(80) NULL,
        expiry_date date NULL,
        quantity_remaining decimal(12,3) NOT NULL,
        created_at datetime NOT NULL CONSTRAINT DF_WarehouseIngredientLots_CreatedAt DEFAULT (GETDATE()),
        verified_by nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
        CONSTRAINT CK_WarehouseIngredientLots_Quantity CHECK (quantity_remaining >= 0),
        CONSTRAINT CK_WarehouseIngredientLots_Batch CHECK (
            (batch_no IS NULL AND expiry_date IS NULL) OR (batch_no IS NOT NULL AND expiry_date IS NOT NULL)),
        CONSTRAINT FK_WarehouseIngredientLots_Stock FOREIGN KEY (warehouse_id, ingredient_id)
            REFERENCES dbo.WarehouseIngredientStocks(warehouse_id, ingredient_id),
        CONSTRAINT FK_WarehouseIngredientLots_PurchaseDetail FOREIGN KEY (po_detail_id)
            REFERENCES dbo.PurchaseOrderDetails(po_detail_id),
        CONSTRAINT FK_WarehouseIngredientLots_Source FOREIGN KEY (source_lot_id)
            REFERENCES dbo.WarehouseIngredientLots(lot_id),
        CONSTRAINT FK_WarehouseIngredientLots_VerifiedBy FOREIGN KEY (verified_by) REFERENCES dbo.Users(user_id)
    );

    CREATE INDEX IX_WarehouseIngredientLots_Stock
        ON dbo.WarehouseIngredientLots (warehouse_id, ingredient_id, expiry_date, lot_id) INCLUDE (quantity_remaining);
    CREATE UNIQUE INDEX UX_WarehouseIngredientLots_PurchaseDetail
        ON dbo.WarehouseIngredientLots (po_detail_id) WHERE po_detail_id IS NOT NULL;
    CREATE UNIQUE INDEX UX_WarehouseIngredientLots_VerifiedBatch
        ON dbo.WarehouseIngredientLots (source_lot_id, batch_no, expiry_date) WHERE source_lot_id IS NOT NULL;

    -- Past issues were tracked by ingredient only, so the balance cannot be attributed to specific batches.
    INSERT dbo.WarehouseIngredientLots (warehouse_id, ingredient_id, quantity_remaining)
    SELECT warehouse_id, ingredient_id, quantity_in_stock
    FROM dbo.WarehouseIngredientStocks
    WHERE quantity_in_stock > 0;
END;

IF COL_LENGTH(N'dbo.InventoryTransactions', N'lot_id') IS NULL
    ALTER TABLE dbo.InventoryTransactions ADD lot_id int NULL
        CONSTRAINT FK_InventoryTransactions_Lot REFERENCES dbo.WarehouseIngredientLots(lot_id);

COMMIT TRANSACTION;
GO
