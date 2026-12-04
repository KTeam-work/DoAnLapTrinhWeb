SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.UQ_PurchaseOrderDetails_PoIng', N'UQ') IS NOT NULL
    ALTER TABLE dbo.PurchaseOrderDetails DROP CONSTRAINT UQ_PurchaseOrderDetails_PoIng;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.PurchaseOrderDetails') AND name = N'IX_PurchaseOrderDetails_PurchaseOrder')
    CREATE INDEX IX_PurchaseOrderDetails_PurchaseOrder ON dbo.PurchaseOrderDetails(po_id);

COMMIT TRANSACTION;
GO
