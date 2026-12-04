SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Recipe', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Recipe ADD issue_warehouse_id int NULL');

IF OBJECT_ID(N'dbo.FK_Recipe_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Recipe ADD CONSTRAINT FK_Recipe_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

COMMIT TRANSACTION;
GO
