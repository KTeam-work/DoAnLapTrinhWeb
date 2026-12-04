-- Convert only size rows that still match the original sample surcharge.
-- Explicit size prices entered after seeding are left as they are.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @LegacySizes TABLE
(
    product_id nchar(10) NOT NULL,
    base_price decimal(12, 2) NOT NULL,
    size_id nchar(10) NOT NULL PRIMARY KEY,
    surcharge decimal(12, 2) NOT NULL
);

INSERT @LegacySizes (product_id, base_price, size_id, surcharge)
VALUES
    (N'PRD01', 35000, N'SZ_M01', 18),
    (N'PRD01', 35000, N'SZ_L01', 6000),
    (N'PRD02', 38000, N'SZ_M02', 0),
    (N'PRD02', 38000, N'SZ_L02', 6000),
    (N'PRD03', 32000, N'SZ_M03', 0),
    (N'PRD03', 32000, N'SZ_L03', 5000),
    (N'PRD04', 38000, N'SZ_M04', 0),
    (N'PRD04', 38000, N'SZ_L04', 6000),
    (N'PRD05', 38000, N'SZ_M05', 0),
    (N'PRD05', 38000, N'SZ_L05', 6000),
    (N'PRD06', 40000, N'SZ_M06', 0),
    (N'PRD06', 40000, N'SZ_L06', 6000),
    (N'PRD07', 45000, N'SZ_M07', 0),
    (N'PRD07', 45000, N'SZ_L07', 6000),
    (N'PRD08', 40000, N'SZ_M08', 0),
    (N'PRD08', 40000, N'SZ_L08', 6000),
    (N'PRD09', 48000, N'SZ_M09', 0),
    (N'PRD09', 48000, N'SZ_L09', 6000),
    (N'PRD10', 45000, N'SZ_M10', 0),
    (N'PRD10', 45000, N'SZ_L10', 6000),
    (N'PRD11', 45000, N'SZ_M11', 0),
    (N'PRD11', 45000, N'SZ_L11', 6000),
    (N'PRD12', 48000, N'SZ_M12', 0),
    (N'PRD12', 48000, N'SZ_L12', 6000),
    (N'PRD13', 45000, N'SZ_M13', 0),
    (N'PRD13', 45000, N'SZ_L13', 6000),
    (N'PRD14', 45000, N'SZ_M14', 0),
    (N'PRD14', 45000, N'SZ_L14', 6000),
    (N'PRD15', 42000, N'SZ_M15', 0),
    (N'PRD15', 42000, N'SZ_L15', 6000),
    (N'PRD01', 35000, N'PS6ff90071', 6000),
    (N'PRD06', 40000, N'PS3777f619', 23);

UPDATE size
SET price_add = legacy.base_price + legacy.surcharge
FROM dbo.ProductSizes AS size
JOIN @LegacySizes AS legacy ON legacy.size_id = size.size_id AND legacy.product_id = size.product_id
JOIN dbo.Products AS product ON product.product_id = size.product_id
WHERE size.price_add = legacy.surcharge AND product.base_price = legacy.base_price;

UPDATE product
SET base_price = 0
FROM dbo.Products AS product
WHERE EXISTS (
    SELECT 1 FROM @LegacySizes AS legacy
    WHERE legacy.product_id = product.product_id AND legacy.base_price = product.base_price
);

COMMIT TRANSACTION;
GO
