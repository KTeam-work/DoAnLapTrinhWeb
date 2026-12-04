IF OBJECT_ID(N'dbo.CustomerCartDrafts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerCartDrafts
    (
        user_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL PRIMARY KEY,
        payload nvarchar(max) NOT NULL,
        updated_at datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_CustomerCartDrafts_Users FOREIGN KEY (user_id) REFERENCES dbo.Users(user_id)
    );
END;
GO
