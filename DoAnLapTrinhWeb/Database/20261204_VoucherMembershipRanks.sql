SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Vouchers', N'minimum_rank') IS NULL
    ALTER TABLE dbo.Vouchers ADD minimum_rank varchar(8) NOT NULL
        CONSTRAINT DF_Vouchers_MinimumRank DEFAULT ('Standard');

IF OBJECT_ID(N'dbo.CK_Vouchers_MinimumRank', N'C') IS NULL
    EXEC(N'ALTER TABLE dbo.Vouchers WITH CHECK ADD CONSTRAINT CK_Vouchers_MinimumRank
        CHECK (minimum_rank IN (''Standard'', ''Gold'', ''VIP''));');

COMMIT TRANSACTION;
GO
