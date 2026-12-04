SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Toppings', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Toppings ADD issue_warehouse_id int NULL');

IF COL_LENGTH(N'dbo.OrderDetailToppings', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.OrderDetailToppings ADD issue_warehouse_id int NULL');

IF OBJECT_ID(N'dbo.FK_Toppings_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Toppings ADD CONSTRAINT FK_Toppings_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

IF OBJECT_ID(N'dbo.FK_OrderDetailToppings_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.OrderDetailToppings ADD CONSTRAINT FK_OrderDetailToppings_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

COMMIT TRANSACTION;
GO
