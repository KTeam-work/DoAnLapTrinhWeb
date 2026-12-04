SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseTransfers (
        transfer_id uniqueidentifier NOT NULL CONSTRAINT PK_WarehouseTransfers PRIMARY KEY,
        transfer_number int IDENTITY(1,1) NOT NULL CONSTRAINT UQ_WarehouseTransfers_Number UNIQUE,
        source_warehouse_id int NOT NULL REFERENCES dbo.Warehouses(id),
        destination_warehouse_id int NOT NULL REFERENCES dbo.Warehouses(id),
        created_by nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL REFERENCES dbo.Users(user_id),
        created_at datetime NOT NULL,
        note nvarchar(250) NULL,
        CONSTRAINT CK_WarehouseTransfers_DifferentWarehouses CHECK (source_warehouse_id <> destination_warehouse_id)
    );
END;

IF OBJECT_ID(N'dbo.WarehouseTransferLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseTransferLines (
        transfer_id uniqueidentifier NOT NULL REFERENCES dbo.WarehouseTransfers(transfer_id),
        source_lot_id int NOT NULL REFERENCES dbo.WarehouseIngredientLots(lot_id),
        destination_lot_id int NOT NULL REFERENCES dbo.WarehouseIngredientLots(lot_id),
        quantity decimal(12,3) NOT NULL,
        CONSTRAINT PK_WarehouseTransferLines PRIMARY KEY (transfer_id, source_lot_id),
        CONSTRAINT UQ_WarehouseTransferLines_DestinationLot UNIQUE (destination_lot_id),
        CONSTRAINT CK_WarehouseTransferLines_Quantity CHECK (quantity > 0)
    );
END;

COMMIT TRANSACTION;
GO
