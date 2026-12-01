SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.PurchaseOrderDetails', 'batch_no') IS NULL
    ALTER TABLE dbo.PurchaseOrderDetails ADD batch_no nvarchar(80) NULL;

IF COL_LENGTH('dbo.Orders', 'redeemed_points') IS NULL
    ALTER TABLE dbo.Orders ADD redeemed_points int NULL
        CONSTRAINT CK_Orders_RedeemedPoints CHECK (redeemed_points >= 0);

IF OBJECT_ID('dbo.Favorites', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Favorites (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId nchar(10) NOT NULL,
        ProductId nchar(10) NOT NULL,
        CreatedAt datetime NOT NULL,
        CONSTRAINT UQ_Favorites_User_Product UNIQUE (UserId, ProductId),
        CONSTRAINT FK_Favorites_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(user_id) ON DELETE CASCADE,
        CONSTRAINT FK_Favorites_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(product_id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID('dbo.Notifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId nchar(10) NOT NULL,
        Title nvarchar(200) NOT NULL,
        Message nvarchar(1000) NOT NULL,
        Type varchar(50) NOT NULL,
        ReferenceId varchar(50) NULL,
        ReferenceType varchar(50) NULL,
        ReadAt datetime NULL,
        CreatedAt datetime NOT NULL,
        CONSTRAINT CHK_Notifications_Type CHECK (Type IN ('SYSTEM', 'LOW_STOCK', 'PROMOTION', 'PAYMENT', 'ORDER_STATUS')),
        CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(user_id) ON DELETE CASCADE
    );
END;

-- Multiple payments can wait for a transaction code, while assigned codes must be unique.
DECLARE @legacyCodeConstraint sysname;
SELECT @legacyCodeConstraint = k.name
FROM sys.key_constraints AS k
JOIN sys.index_columns AS ic
    ON ic.object_id = k.parent_object_id AND ic.index_id = k.unique_index_id AND ic.key_ordinal = 1
WHERE k.parent_object_id = OBJECT_ID('dbo.Payments')
    AND k.type = 'UQ'
    AND COL_NAME(ic.object_id, ic.column_id) = 'transaction_code'
    AND NOT EXISTS (
        SELECT 1 FROM sys.index_columns AS other
        WHERE other.object_id = ic.object_id AND other.index_id = ic.index_id AND other.key_ordinal > 1
    );

IF @legacyCodeConstraint IS NOT NULL
BEGIN
    DECLARE @dropLegacyCodeConstraint nvarchar(max) =
        N'ALTER TABLE dbo.Payments DROP CONSTRAINT ' + QUOTENAME(@legacyCodeConstraint) + N';';
    EXEC sys.sp_executesql @dropLegacyCodeConstraint;
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Payments') AND name = 'UX_Payments_TransactionCode'
)
    CREATE UNIQUE INDEX UX_Payments_TransactionCode ON dbo.Payments(transaction_code)
        WHERE transaction_code IS NOT NULL;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Customers') AND name = 'UX_Customers_Phone'
)
    CREATE UNIQUE INDEX UX_Customers_Phone ON dbo.Customers(phone) WHERE phone IS NOT NULL;

;WITH linked_phones AS (
    SELECT c.customer_id, LTRIM(RTRIM(u.phone)) AS phone,
        COUNT(*) OVER (PARTITION BY LTRIM(RTRIM(u.phone))) AS phone_count
    FROM dbo.Customers AS c
    JOIN dbo.Users AS u ON u.user_id = c.user_id
    WHERE c.phone IS NULL AND NULLIF(LTRIM(RTRIM(u.phone)), '') IS NOT NULL
)
UPDATE c SET phone = p.phone
FROM dbo.Customers AS c
JOIN linked_phones AS p ON p.customer_id = c.customer_id
WHERE p.phone_count = 1
    AND NOT EXISTS (SELECT 1 FROM dbo.Customers AS other WHERE other.phone = p.phone);

COMMIT TRANSACTION;
