IF COL_LENGTH(N'dbo.Vouchers', N'is_birthday') IS NULL
    ALTER TABLE dbo.Vouchers ADD is_birthday bit NOT NULL
        CONSTRAINT DF_Vouchers_IsBirthday DEFAULT (0) WITH VALUES;
GO
