-- Run in the LumiTea database after importing the base schema.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.SizeDefinitions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SizeDefinitions (
        id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_SizeDefinitions PRIMARY KEY,
        symbol varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT UQ_SizeDefinitions_Symbol UNIQUE,
        name nvarchar(100) NOT NULL
    );
END;

IF COL_LENGTH(N'dbo.ProductSizes', N'definition_id') IS NULL
BEGIN
    ALTER TABLE dbo.ProductSizes ADD definition_id int NULL;

    EXEC(N'
        SELECT p.size_id, UPPER(LTRIM(RTRIM(CASE WHEN LTRIM(p.size_name) LIKE ''Size %''
            THEN SUBSTRING(LTRIM(p.size_name), 6, 10) ELSE p.size_name END))) AS symbol
        INTO #LegacySizes FROM dbo.ProductSizes p;

        INSERT dbo.SizeDefinitions (symbol, name)
        SELECT seed.symbol, seed.name
        FROM (VALUES (''S'', N''Size nhỏ''), (''M'', N''Size vừa''), (''L'', N''Size lớn'')) seed(symbol, name)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.SizeDefinitions d WHERE d.symbol = seed.symbol);

        INSERT dbo.SizeDefinitions (symbol, name)
        SELECT DISTINCT l.symbol, N''Size '' + l.symbol FROM #LegacySizes l
        WHERE NOT EXISTS (SELECT 1 FROM dbo.SizeDefinitions d WHERE d.symbol = l.symbol);

        UPDATE p SET definition_id = d.id FROM dbo.ProductSizes p
        JOIN #LegacySizes l ON l.size_id = p.size_id JOIN dbo.SizeDefinitions d ON d.symbol = l.symbol;

        ALTER TABLE dbo.ProductSizes ALTER COLUMN definition_id int NOT NULL;
        ALTER TABLE dbo.ProductSizes ADD CONSTRAINT FK_ProductSizes_SizeDefinitions
            FOREIGN KEY (definition_id) REFERENCES dbo.SizeDefinitions (id);
        CREATE INDEX IX_ProductSizes_Definition ON dbo.ProductSizes (definition_id, product_id);
    ');
END;

COMMIT TRANSACTION;
