SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Toppings', N'ingredient_id') IS NULL
BEGIN
    ALTER TABLE dbo.Toppings ADD ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL, ingredient_quantity decimal(12, 3) NULL;
END;

IF OBJECT_ID(N'dbo.FK_Toppings_Ingredients', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.Toppings ADD CONSTRAINT FK_Toppings_Ingredients FOREIGN KEY (ingredient_id) REFERENCES dbo.Ingredients (ingredient_id);
    EXEC(N'ALTER TABLE dbo.Toppings ADD CONSTRAINT CK_Toppings_IngredientQuantity
        CHECK ((ingredient_id IS NULL AND ingredient_quantity IS NULL) OR
               (ingredient_id IS NOT NULL AND ingredient_quantity IS NOT NULL AND ingredient_quantity > 0));');
END;

IF COL_LENGTH(N'dbo.OrderDetailToppings', N'ingredient_id') IS NULL
BEGIN
    ALTER TABLE dbo.OrderDetailToppings ADD ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL, ingredient_quantity decimal(12, 3) NULL;
END;

IF OBJECT_ID(N'dbo.FK_OrderDetailToppings_Ingredients', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.OrderDetailToppings ADD CONSTRAINT FK_OrderDetailToppings_Ingredients FOREIGN KEY (ingredient_id) REFERENCES dbo.Ingredients (ingredient_id);
    EXEC(N'ALTER TABLE dbo.OrderDetailToppings ADD CONSTRAINT CK_OrderDetailToppings_IngredientQuantity
        CHECK ((ingredient_id IS NULL AND ingredient_quantity IS NULL) OR
               (ingredient_id IS NOT NULL AND ingredient_quantity IS NOT NULL AND ingredient_quantity > 0));');
END;

COMMIT TRANSACTION;
GO
