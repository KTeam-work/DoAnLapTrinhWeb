SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Ingredients', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Ingredients ADD issue_warehouse_id int NULL');

IF OBJECT_ID(N'dbo.FK_Ingredients_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Ingredients ADD CONSTRAINT FK_Ingredients_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

IF COL_LENGTH(N'dbo.Orders', N'stock_consumed_at') IS NULL
BEGIN
    EXEC(N'ALTER TABLE dbo.Orders ADD stock_consumed_at datetime NULL');

    EXEC(N'UPDATE o SET stock_consumed_at = used.last_issue
        FROM dbo.Orders o
        JOIN (
            SELECT d.order_id, MAX(i.created_at) AS last_issue
            FROM dbo.InventoryTransactions i
            JOIN dbo.OrderDetails d ON d.order_detail_id = i.order_detail_id
            WHERE i.type = ''OUT''
            GROUP BY d.order_id
        ) used ON used.order_id = o.order_id');
END;

COMMIT TRANSACTION;
GO
