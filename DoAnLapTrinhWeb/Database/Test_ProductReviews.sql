-- Chỉ dùng trên database kiểm thử của đồ án.
-- Database mới: chạy QUANLYBANTRASUA_Full.sql, sau đó 20261203_ProductReviewEnhancements.sql.
-- Database đã có: chạy 20261203_ProductReviewEnhancements.sql nếu chưa cập nhật phần đánh giá.
-- Sau khi chạy file này, đăng nhập bằng review_test / ReviewTest!2026.
-- PRD01: gửi đánh giá 1-5 sao, tải lại trang rồi sửa đánh giá vừa gửi.
-- PRD02: mở đánh giá có sẵn và kiểm tra phản hồi sau khi admin trả lời.
-- PRD03: đơn đã hủy, trang chỉ cho đọc đánh giá.
-- Chạy lại giữ nguyên dữ liệu đã tạo, kể cả đánh giá đã sửa khi kiểm thử.

USE [QUANLYBANTRASUA];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF OBJECT_ID(N'dbo.ProductReviewEditHistory', N'U') IS NULL
    OR COL_LENGTH(N'dbo.ProductReviews', N'updated_at') IS NULL
    OR COL_LENGTH(N'dbo.ProductReviews', N'admin_reply') IS NULL
    OR COL_LENGTH(N'dbo.ProductReviews', N'admin_reply_at') IS NULL
    OR COL_LENGTH(N'dbo.ProductReviews', N'admin_reply_by') IS NULL
    THROW 51000, N'Hãy chạy 20261203_ProductReviewEnhancements.sql trước.', 1;

DECLARE @userId nchar(10) = N'UTESTRV001';
DECLARE @customerId nchar(10) = N'CTESTRV001';
DECLARE @completedOrder nchar(10) = N'OTESTRV001';
DECLARE @cancelledOrder nchar(10) = N'OTESTRV002';
DECLARE @username varchar(50) = 'review_test';
DECLARE @email varchar(100) = 'review_test@example.test';

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
        WHERE user_id = @userId AND username = @username AND email = @email
    )
    BEGIN
        DECLARE @roleId nchar(10) = (
            SELECT TOP (1) role_id FROM dbo.Roles WHERE role_name = 'Customer' ORDER BY role_id
        );
        IF @roleId IS NULL
            THROW 51001, N'Database thiếu vai trò Customer.', 1;

        DECLARE @items TABLE (
            product_id nchar(10) PRIMARY KEY,
            size_id nchar(10) NOT NULL,
            price decimal(12, 2) NOT NULL
        );

        INSERT @items (product_id, size_id, price)
        SELECT p.product_id, s.size_id, s.price_add
        FROM dbo.Products AS p
        CROSS APPLY (
            SELECT TOP (1) size_id, price_add
            FROM dbo.ProductSizes
            WHERE product_id = p.product_id AND status = 'Active'
            ORDER BY price_add, size_id
        ) AS s
        WHERE p.status = 'Available' AND p.product_id IN (N'PRD01', N'PRD02', N'PRD03');

        IF (SELECT COUNT(*) FROM @items) <> 3
            THROW 51002, N'Cần PRD01, PRD02 và PRD03 đang bán và có size hoạt động.', 1;

        DECLARE @completedTotal decimal(12, 2) = (SELECT SUM(price) FROM @items WHERE product_id <> N'PRD03');
        DECLARE @cancelledTotal decimal(12, 2) = (SELECT price FROM @items WHERE product_id = N'PRD03');

        INSERT dbo.Users (user_id, role_id, username, password, full_name, email, status)
        VALUES (@userId, @roleId, @username,
            'pbkdf2-sha256$xVH5c7WfrilpQFmIVJxeWw==$O2F+5ZngvVzqhSzufWOt1RR/GksVqDZvG49Ot0XjLsI=',
            N'Khách kiểm thử đánh giá', @email, 'Active');

        INSERT dbo.Customers (customer_id, user_id, full_name, email, loyalty_point)
        VALUES (@customerId, @userId, N'Khách kiểm thử đánh giá', @email, 0);

        INSERT dbo.Orders (order_id, customer_id, user_id, source, delivery_type, discount_amount, total_amount, status, note)
        VALUES
            (@completedOrder, @customerId, @userId, 'Online', 'Pickup', 0, @completedTotal, 'Completed', N'Đơn mẫu kiểm thử đánh giá'),
            (@cancelledOrder, @customerId, @userId, 'Online', 'Pickup', 0, @cancelledTotal, 'Cancelled', N'Đơn mẫu kiểm thử đánh giá');

        INSERT dbo.OrderDetails (order_detail_id, order_id, product_id, size_id, quantity, unit_price_snapshot, total_price_snapshot)
        SELECT N'DTESTRV' + RIGHT(RTRIM(product_id), 2),
            CASE WHEN product_id = N'PRD03' THEN @cancelledOrder ELSE @completedOrder END,
            product_id, size_id, 1, price, price
        FROM @items;

        INSERT dbo.Payments (payment_id, order_id, payment_method, amount, payment_status, paid_at)
        VALUES (N'PTESTRV001', @completedOrder, 'Cash', @completedTotal, 'Paid', GETDATE());

        INSERT dbo.ProductReviews (review_id, customer_id, product_id, rating, comment)
        VALUES (N'RTESTRV001', @customerId, N'PRD02', 4, N'Mùi trà thơm, vị ngọt vừa.');
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT RTRIM(d.product_id) AS [Mã món], p.name AS [Tên món], o.status AS [Trạng thái đơn],
    r.rating AS [Số sao hiện tại],
    CASE
        WHEN o.status <> 'Completed' THEN N'Chỉ xem đánh giá'
        WHEN r.review_id IS NULL THEN N'Gửi đánh giá mới'
        ELSE N'Sửa đánh giá đã gửi'
    END AS [Thao tác trên web]
FROM dbo.Orders AS o
JOIN dbo.OrderDetails AS d ON d.order_id = o.order_id
JOIN dbo.Products AS p ON p.product_id = d.product_id
LEFT JOIN dbo.ProductReviews AS r ON r.product_id = d.product_id AND r.customer_id = @customerId
WHERE o.customer_id = @customerId AND o.order_id IN (@completedOrder, @cancelledOrder)
ORDER BY d.product_id;
