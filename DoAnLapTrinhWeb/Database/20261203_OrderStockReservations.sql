SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.OrderStockReservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderStockReservations (
        transaction_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT PK_OrderStockReservations PRIMARY KEY,
        order_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        order_detail_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        warehouse_id int NOT NULL,
        ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        quantity decimal(12, 3) NOT NULL CONSTRAINT CK_OrderStockReservations_Quantity CHECK (quantity > 0),
        reason nvarchar(255) NOT NULL,
        expires_at_utc datetime2(0) NULL,
        CONSTRAINT FK_OrderStockReservations_Order FOREIGN KEY (order_id) REFERENCES dbo.Orders(order_id),
        CONSTRAINT FK_OrderStockReservations_OrderDetail FOREIGN KEY (order_detail_id) REFERENCES dbo.OrderDetails(order_detail_id),
        CONSTRAINT FK_OrderStockReservations_WarehouseStock FOREIGN KEY (warehouse_id, ingredient_id)
            REFERENCES dbo.WarehouseIngredientStocks(warehouse_id, ingredient_id)
    );

    CREATE INDEX IX_OrderStockReservations_Order ON dbo.OrderStockReservations(order_id);
    CREATE INDEX IX_OrderStockReservations_Stock ON dbo.OrderStockReservations(warehouse_id, ingredient_id, expires_at_utc)
        INCLUDE (order_id, quantity);
END;

COMMIT TRANSACTION;
GO
