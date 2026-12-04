SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.ProductReviews', N'updated_at') IS NULL
    ALTER TABLE dbo.ProductReviews ADD updated_at datetime NULL;

IF COL_LENGTH(N'dbo.ProductReviews', N'admin_reply') IS NULL
    ALTER TABLE dbo.ProductReviews ADD admin_reply nvarchar(500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;

IF COL_LENGTH(N'dbo.ProductReviews', N'admin_reply_at') IS NULL
    ALTER TABLE dbo.ProductReviews ADD admin_reply_at datetime NULL;

IF COL_LENGTH(N'dbo.ProductReviews', N'admin_reply_by') IS NULL
    ALTER TABLE dbo.ProductReviews ADD admin_reply_by nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProductReviews_AdminReplyBy')
    ALTER TABLE dbo.ProductReviews
        ADD CONSTRAINT FK_ProductReviews_AdminReplyBy
        FOREIGN KEY (admin_reply_by) REFERENCES dbo.Users (user_id);

IF OBJECT_ID(N'dbo.ProductReviewEditHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductReviewEditHistory (
        edit_id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_ProductReviewEditHistory PRIMARY KEY,
        review_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        customer_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        previous_rating int NOT NULL,
        previous_comment nvarchar(1000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
        edited_at datetime NOT NULL CONSTRAINT DF_ProductReviewEditHistory_EditedAt DEFAULT (GETDATE()),
        CONSTRAINT FK_ProductReviewEditHistory_ProductReviews
            FOREIGN KEY (review_id) REFERENCES dbo.ProductReviews (review_id),
        CONSTRAINT FK_ProductReviewEditHistory_Customers
            FOREIGN KEY (customer_id) REFERENCES dbo.Customers (customer_id),
        CONSTRAINT CK_ProductReviewEditHistory_Rating CHECK (previous_rating BETWEEN 1 AND 5)
    );
END;

COMMIT TRANSACTION;
GO
