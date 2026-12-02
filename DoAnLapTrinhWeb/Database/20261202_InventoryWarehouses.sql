SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Warehouses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Warehouses (
        id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Warehouses PRIMARY KEY,
        name nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT UQ_Warehouses_Name UNIQUE
    );

    INSERT dbo.Warehouses (name) VALUES
        (N'Kho Chính - Trụ sở Quận 1'),
        (N'Kho Topping & Bột Nguyên Liệu'),
        (N'Kho Lạnh (Sữa tươi & Cream)'),
        (N'Kho Bao Bì & Muỗng Ly');
END;

IF COL_LENGTH(N'dbo.PurchaseOrders', N'warehouse_id') IS NULL
    ALTER TABLE dbo.PurchaseOrders ADD warehouse_id int NULL;

IF OBJECT_ID(N'dbo.FK_PurchaseOrders_Warehouses', N'F') IS NULL
    ALTER TABLE dbo.PurchaseOrders ADD CONSTRAINT FK_PurchaseOrders_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id);

COMMIT TRANSACTION;
GO
