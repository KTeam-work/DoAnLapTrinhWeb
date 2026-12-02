SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Ingredients', N'is_order_bag') IS NULL
    EXEC(N'ALTER TABLE dbo.Ingredients ADD is_order_bag bit NOT NULL
        CONSTRAINT DF_Ingredients_IsOrderBag DEFAULT (0) WITH VALUES');

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Ingredients') AND name = N'UX_Ingredients_OrderBag')
    EXEC(N'CREATE UNIQUE INDEX UX_Ingredients_OrderBag ON dbo.Ingredients(is_order_bag) WHERE is_order_bag = 1');

IF OBJECT_ID(N'dbo.CK_Ingredients_ActiveOrderBag', N'C') IS NULL
    EXEC(N'ALTER TABLE dbo.Ingredients ADD CONSTRAINT CK_Ingredients_ActiveOrderBag
        CHECK (is_order_bag = 0 OR status = ''Active'')');

IF COL_LENGTH(N'dbo.Orders', N'bag_ingredient_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Orders ADD bag_ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL');

IF OBJECT_ID(N'dbo.FK_Orders_BagIngredient', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Orders ADD CONSTRAINT FK_Orders_BagIngredient
        FOREIGN KEY (bag_ingredient_id) REFERENCES dbo.Ingredients(ingredient_id)');

COMMIT TRANSACTION;
GO
