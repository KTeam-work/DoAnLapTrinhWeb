-- Full schema and data export for QUANLYBANTRASUA.
-- Run the entire file in SQL Server Management Studio against your target instance.
-- An existing QUANLYBANTRASUA database is left untouched.
USE [master];
GO

IF DB_ID(N'QUANLYBANTRASUA') IS NOT NULL
BEGIN
    RAISERROR (N'QUANLYBANTRASUA already exists. Run this script on an instance where that database name is available.', 16, 1);
    SET NOEXEC ON;
END
ELSE
    EXEC (N'CREATE DATABASE [QUANLYBANTRASUA] COLLATE SQL_Latin1_General_CP1_CI_AS');
GO

USE [QUANLYBANTRASUA];
GO

SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Table definitions, constraints and indexes.
SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Categories](
	[category_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[category_name] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[description] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__Categori__D54EE9B4ABC4A424] PRIMARY KEY CLUSTERED 
(
	[category_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Categori__5189E2550DC023D3] UNIQUE NONCLUSTERED 
(
	[category_name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Categories] ADD  CONSTRAINT [DF__Categorie__statu__4D94879B]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[Categories]  WITH CHECK ADD  CONSTRAINT [CK__Categorie__statu__4E88ABD4] CHECK  (([status]='Inactive' OR [status]='Active'))
ALTER TABLE [dbo].[Categories] CHECK CONSTRAINT [CK__Categorie__statu__4E88ABD4]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Ingredients](
	[ingredient_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[name] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[unit] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[quantity_in_stock] [decimal](12, 3) NOT NULL,
	[min_threshold] [decimal](12, 3) NOT NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__Ingredie__B0E453CF7FA8772A] PRIMARY KEY CLUSTERED 
(
	[ingredient_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Ingredie__72E12F1B30678DBA] UNIQUE NONCLUSTERED 
(
	[name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Ingredients] ADD  CONSTRAINT [DF__Ingredien__quant__14270015]  DEFAULT ((0)) FOR [quantity_in_stock]
ALTER TABLE [dbo].[Ingredients] ADD  CONSTRAINT [DF__Ingredien__min_t__160F4887]  DEFAULT ((0)) FOR [min_threshold]
ALTER TABLE [dbo].[Ingredients] ADD  CONSTRAINT [DF__Ingredien__statu__17F790F9]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[Ingredients]  WITH CHECK ADD  CONSTRAINT [CK__Ingredien__min_t__17036CC0] CHECK  (([min_threshold]>=(0)))
ALTER TABLE [dbo].[Ingredients] CHECK CONSTRAINT [CK__Ingredien__min_t__17036CC0]
ALTER TABLE [dbo].[Ingredients]  WITH CHECK ADD  CONSTRAINT [CK__Ingredien__quant__151B244E] CHECK  (([quantity_in_stock]>=(0)))
ALTER TABLE [dbo].[Ingredients] CHECK CONSTRAINT [CK__Ingredien__quant__151B244E]
ALTER TABLE [dbo].[Ingredients]  WITH CHECK ADD  CONSTRAINT [CK__Ingredien__statu__18EBB532] CHECK  (([status]='Inactive' OR [status]='Active'))
ALTER TABLE [dbo].[Ingredients] CHECK CONSTRAINT [CK__Ingredien__statu__18EBB532]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Roles](
	[role_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[role_name] [varchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[description] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
 CONSTRAINT [PK__Roles__760965CCB3888A89] PRIMARY KEY CLUSTERED 
(
	[role_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Roles__783254B1B8BE78E4] UNIQUE NONCLUSTERED 
(
	[role_name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Roles]  WITH CHECK ADD  CONSTRAINT [CK__Roles__role_name__38996AB5] CHECK  (([role_name]<>''))
ALTER TABLE [dbo].[Roles] CHECK CONSTRAINT [CK__Roles__role_name__38996AB5]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Shifts](
	[shift_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[shift_name] [nvarchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[start_time] [time](7) NOT NULL,
	[end_time] [time](7) NOT NULL,
	[description] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
 CONSTRAINT [PK__Shifts__7B267220C4BF6A5E] PRIMARY KEY CLUSTERED 
(
	[shift_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Shifts__0775CBB18749A9A3] UNIQUE NONCLUSTERED 
(
	[shift_name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Shifts]  WITH CHECK ADD  CONSTRAINT [CK_Shifts_Time] CHECK  (([start_time]<>[end_time]))
ALTER TABLE [dbo].[Shifts] CHECK CONSTRAINT [CK_Shifts_Time]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Suppliers](
	[supplier_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[supplier_name] [nvarchar](150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[contact_name] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[phone] [varchar](15) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[email] [varchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[address] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[created_at] [datetime] NOT NULL,
 CONSTRAINT [PK__Supplier__6EE594E81806544F] PRIMARY KEY CLUSTERED 
(
	[supplier_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Supplier__8218683411ED6A69] UNIQUE NONCLUSTERED 
(
	[supplier_name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Supplier__AB6E616434291744] UNIQUE NONCLUSTERED 
(
	[email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Supplier__B43B145F3DA072B2] UNIQUE NONCLUSTERED 
(
	[phone] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Suppliers] ADD  CONSTRAINT [DF__Suppliers__statu__1EA48E88]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[Suppliers] ADD  CONSTRAINT [DF__Suppliers__creat__208CD6FA]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[Suppliers]  WITH CHECK ADD  CONSTRAINT [CK__Suppliers__statu__1F98B2C1] CHECK  (([status]='Inactive' OR [status]='Active'))
ALTER TABLE [dbo].[Suppliers] CHECK CONSTRAINT [CK__Suppliers__statu__1F98B2C1]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Toppings](
	[topping_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[name] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[price] [decimal](12, 2) NOT NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__Toppings__141E1E06DC1AEB53] PRIMARY KEY CLUSTERED 
(
	[topping_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Toppings__72E12F1B3E93E98A] UNIQUE NONCLUSTERED 
(
	[name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Toppings] ADD  CONSTRAINT [DF__Toppings__status__619B8048]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[Toppings]  WITH CHECK ADD  CONSTRAINT [CK__Toppings__price__60A75C0F] CHECK  (([price]>=(0)))
ALTER TABLE [dbo].[Toppings] CHECK CONSTRAINT [CK__Toppings__price__60A75C0F]
ALTER TABLE [dbo].[Toppings]  WITH CHECK ADD  CONSTRAINT [CK__Toppings__status__628FA481] CHECK  (([status]='Inactive' OR [status]='Active'))
ALTER TABLE [dbo].[Toppings] CHECK CONSTRAINT [CK__Toppings__status__628FA481]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Vouchers](
	[voucher_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[code] [varchar](30) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[type] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[value] [decimal](12, 2) NOT NULL,
	[min_order_amount] [decimal](12, 2) NOT NULL,
	[start_date] [datetime] NOT NULL,
	[end_date] [datetime] NOT NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__Vouchers__80B6FFA83A8FBF6D] PRIMARY KEY CLUSTERED 
(
	[voucher_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Vouchers__357D4CF9B933FC2B] UNIQUE NONCLUSTERED 
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Vouchers] ADD  CONSTRAINT [DF__Vouchers__min_or__73BA3083]  DEFAULT ((0)) FOR [min_order_amount]
ALTER TABLE [dbo].[Vouchers] ADD  CONSTRAINT [DF__Vouchers__status__75A278F5]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[Vouchers]  WITH CHECK ADD  CONSTRAINT [CK__Vouchers__min_or__74AE54BC] CHECK  (([min_order_amount]>=(0)))
ALTER TABLE [dbo].[Vouchers] CHECK CONSTRAINT [CK__Vouchers__min_or__74AE54BC]
ALTER TABLE [dbo].[Vouchers]  WITH CHECK ADD  CONSTRAINT [CK__Vouchers__type__71D1E811] CHECK  (([type]='Fixed' OR [type]='Percent'))
ALTER TABLE [dbo].[Vouchers] CHECK CONSTRAINT [CK__Vouchers__type__71D1E811]
ALTER TABLE [dbo].[Vouchers]  WITH CHECK ADD  CONSTRAINT [CK__Vouchers__value__72C60C4A] CHECK  (([value]>=(0)))
ALTER TABLE [dbo].[Vouchers] CHECK CONSTRAINT [CK__Vouchers__value__72C60C4A]
ALTER TABLE [dbo].[Vouchers]  WITH CHECK ADD  CONSTRAINT [CK_Vouchers_EndDate] CHECK  (([end_date]>[start_date]))
ALTER TABLE [dbo].[Vouchers] CHECK CONSTRAINT [CK_Vouchers_EndDate]
ALTER TABLE [dbo].[Vouchers]  WITH CHECK ADD  CONSTRAINT [CK_Vouchers_Value] CHECK  (([value]>=(0) AND ([type]<>'Percent' OR [value]<=(100))))
ALTER TABLE [dbo].[Vouchers] CHECK CONSTRAINT [CK_Vouchers_Value]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Products](
	[product_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[category_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[name] [nvarchar](150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[base_price] [decimal](12, 2) NOT NULL,
	[image_url] [varchar](500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[description] [nvarchar](500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
 CONSTRAINT [PK__Products__47027DF5DF5798D4] PRIMARY KEY CLUSTERED 
(
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Products] ADD  CONSTRAINT [DF__Products__status__534D60F1]  DEFAULT ('Available') FOR [status]
ALTER TABLE [dbo].[Products]  WITH CHECK ADD  CONSTRAINT [FK__Products__catego__5165187F] FOREIGN KEY([category_id])
REFERENCES [dbo].[Categories] ([category_id])
ALTER TABLE [dbo].[Products] CHECK CONSTRAINT [FK__Products__catego__5165187F]
ALTER TABLE [dbo].[Products]  WITH CHECK ADD  CONSTRAINT [CK__Products__base_p__52593CB8] CHECK  (([base_price]>=(0)))
ALTER TABLE [dbo].[Products] CHECK CONSTRAINT [CK__Products__base_p__52593CB8]
ALTER TABLE [dbo].[Products]  WITH CHECK ADD  CONSTRAINT [CK__Products__status__5441852A] CHECK  (([status]='Unavailable' OR [status]='Available'))
ALTER TABLE [dbo].[Products] CHECK CONSTRAINT [CK__Products__status__5441852A]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Users](
	[user_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[role_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[username] [varchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[password] [varchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[full_name] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[email] [varchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[phone] [varchar](15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[created_at] [datetime] NOT NULL,
 CONSTRAINT [PK__Users__B9BE370FD4D72624] PRIMARY KEY CLUSTERED 
(
	[user_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Users__AB6E6164E38039D8] UNIQUE NONCLUSTERED 
(
	[email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ__Users__F3DBC57266CB2B59] UNIQUE NONCLUSTERED 
(
	[username] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF__Users__status__3E52440B]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF__Users__created_a__403A8C7D]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [FK__Users__role_id__3D5E1FD2] FOREIGN KEY([role_id])
REFERENCES [dbo].[Roles] ([role_id])
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [FK__Users__role_id__3D5E1FD2]
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [CK__Users__status__3F466844] CHECK  (([status]='Locked' OR [status]='Inactive' OR [status]='Active'))
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [CK__Users__status__3F466844]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Customers](
	[customer_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[user_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[full_name] [nvarchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[phone] [varchar](15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[email] [varchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[birthday] [date] NULL,
	[loyalty_point] [int] NOT NULL,
	[created_at] [datetime] NOT NULL,
 CONSTRAINT [PK__Customer__CD65CB858B255BDC] PRIMARY KEY CLUSTERED 
(
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

SET ANSI_PADDING ON

CREATE UNIQUE NONCLUSTERED INDEX [UX_Customers_Phone] ON [dbo].[Customers]
(
	[phone] ASC
)
WHERE ([phone] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
SET ANSI_PADDING ON

CREATE UNIQUE NONCLUSTERED INDEX [UX_Customers_user_id] ON [dbo].[Customers]
(
	[user_id] ASC
)
WHERE ([user_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
ALTER TABLE [dbo].[Customers] ADD  CONSTRAINT [DF__Customers__loyal__6C190EBB]  DEFAULT ((0)) FOR [loyalty_point]
ALTER TABLE [dbo].[Customers] ADD  CONSTRAINT [DF__Customers__creat__6E01572D]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[Customers]  WITH CHECK ADD  CONSTRAINT [FK__Customers__user___6B24EA82] FOREIGN KEY([user_id])
REFERENCES [dbo].[Users] ([user_id])
ALTER TABLE [dbo].[Customers] CHECK CONSTRAINT [FK__Customers__user___6B24EA82]
ALTER TABLE [dbo].[Customers]  WITH CHECK ADD  CONSTRAINT [CK__Customers__loyal__6D0D32F4] CHECK  (([loyalty_point]>=(0)))
ALTER TABLE [dbo].[Customers] CHECK CONSTRAINT [CK__Customers__loyal__6D0D32F4]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Favorites](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[ProductId] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
 CONSTRAINT [PK__Favorite__3214EC07324BE631] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_Favorites_User_Product] UNIQUE NONCLUSTERED 
(
	[UserId] ASC,
	[ProductId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Favorites] ADD  CONSTRAINT [DF__Favorites__Creat__6BE40491]  DEFAULT (getdate()) FOR [CreatedAt]
ALTER TABLE [dbo].[Favorites]  WITH CHECK ADD  CONSTRAINT [FK_Favorites_Products] FOREIGN KEY([ProductId])
REFERENCES [dbo].[Products] ([product_id])
ON DELETE CASCADE
ALTER TABLE [dbo].[Favorites] CHECK CONSTRAINT [FK_Favorites_Products]
ALTER TABLE [dbo].[Favorites]  WITH CHECK ADD  CONSTRAINT [FK_Favorites_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([user_id])
ON DELETE CASCADE
ALTER TABLE [dbo].[Favorites] CHECK CONSTRAINT [FK_Favorites_Users]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Notifications](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[Title] [nvarchar](200) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[Message] [nvarchar](1000) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[Type] [varchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[ReferenceId] [varchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[ReferenceType] [varchar](50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[ReadAt] [datetime] NULL,
	[CreatedAt] [datetime] NOT NULL,
 CONSTRAINT [PK__Notifica__3214EC0713CA9B76] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Notifications] ADD  CONSTRAINT [DF__Notificat__Creat__70A8B9AE]  DEFAULT (getdate()) FOR [CreatedAt]
ALTER TABLE [dbo].[Notifications]  WITH CHECK ADD  CONSTRAINT [FK_Notifications_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([user_id])
ON DELETE CASCADE
ALTER TABLE [dbo].[Notifications] CHECK CONSTRAINT [FK_Notifications_Users]
ALTER TABLE [dbo].[Notifications]  WITH CHECK ADD  CONSTRAINT [CHK_Notifications_Type] CHECK  (([Type]='SYSTEM' OR [Type]='LOW_STOCK' OR [Type]='PROMOTION' OR [Type]='PAYMENT' OR [Type]='ORDER_STATUS'))
ALTER TABLE [dbo].[Notifications] CHECK CONSTRAINT [CHK_Notifications_Type]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[ProductSizes](
	[size_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[product_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[size_name] [varchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[price_add] [decimal](12, 2) NOT NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__ProductS__0DCACE31D720E9B4] PRIMARY KEY CLUSTERED 
(
	[size_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_ProductSizes_Composite] UNIQUE NONCLUSTERED 
(
	[product_id] ASC,
	[size_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_ProductSizes_ProdSize] UNIQUE NONCLUSTERED 
(
	[product_id] ASC,
	[size_name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[ProductSizes] ADD  CONSTRAINT [DF__ProductSi__price__59FA5E80]  DEFAULT ((0)) FOR [price_add]
ALTER TABLE [dbo].[ProductSizes] ADD  CONSTRAINT [DF__ProductSi__statu__5BE2A6F2]  DEFAULT ('Active') FOR [status]
ALTER TABLE [dbo].[ProductSizes]  WITH CHECK ADD  CONSTRAINT [FK__ProductSi__produ__59063A47] FOREIGN KEY([product_id])
REFERENCES [dbo].[Products] ([product_id])
ALTER TABLE [dbo].[ProductSizes] CHECK CONSTRAINT [FK__ProductSi__produ__59063A47]
ALTER TABLE [dbo].[ProductSizes]  WITH CHECK ADD  CONSTRAINT [CK__ProductSi__price__5AEE82B9] CHECK  (([price_add]>=(0)))
ALTER TABLE [dbo].[ProductSizes] CHECK CONSTRAINT [CK__ProductSi__price__5AEE82B9]
ALTER TABLE [dbo].[ProductSizes]  WITH CHECK ADD  CONSTRAINT [CK__ProductSi__statu__5CD6CB2B] CHECK  (([status]='Inactive' OR [status]='Active'))
ALTER TABLE [dbo].[ProductSizes] CHECK CONSTRAINT [CK__ProductSi__statu__5CD6CB2B]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[ProductToppings](
	[id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[product_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[topping_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[is_allowed] [bit] NOT NULL,
 CONSTRAINT [PK__ProductT__3213E83F546C327E] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_ProductToppings_ProdTop] UNIQUE NONCLUSTERED 
(
	[product_id] ASC,
	[topping_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[ProductToppings] ADD  CONSTRAINT [DF__ProductTo__is_al__68487DD7]  DEFAULT ((1)) FOR [is_allowed]
ALTER TABLE [dbo].[ProductToppings]  WITH CHECK ADD  CONSTRAINT [FK__ProductTo__produ__66603565] FOREIGN KEY([product_id])
REFERENCES [dbo].[Products] ([product_id])
ALTER TABLE [dbo].[ProductToppings] CHECK CONSTRAINT [FK__ProductTo__produ__66603565]
ALTER TABLE [dbo].[ProductToppings]  WITH CHECK ADD  CONSTRAINT [FK__ProductTo__toppi__6754599E] FOREIGN KEY([topping_id])
REFERENCES [dbo].[Toppings] ([topping_id])
ALTER TABLE [dbo].[ProductToppings] CHECK CONSTRAINT [FK__ProductTo__toppi__6754599E]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[PurchaseOrders](
	[po_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[supplier_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[user_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[total_amount] [decimal](12, 2) NOT NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[created_at] [datetime] NOT NULL,
 CONSTRAINT [PK__Purchase__368DA7F0F8EAADCB] PRIMARY KEY CLUSTERED 
(
	[po_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[PurchaseOrders] ADD  CONSTRAINT [DF__PurchaseO__statu__2645B050]  DEFAULT ('Pending') FOR [status]
ALTER TABLE [dbo].[PurchaseOrders] ADD  CONSTRAINT [DF__PurchaseO__creat__282DF8C2]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[PurchaseOrders]  WITH CHECK ADD  CONSTRAINT [FK__PurchaseO__suppl__236943A5] FOREIGN KEY([supplier_id])
REFERENCES [dbo].[Suppliers] ([supplier_id])
ALTER TABLE [dbo].[PurchaseOrders] CHECK CONSTRAINT [FK__PurchaseO__suppl__236943A5]
ALTER TABLE [dbo].[PurchaseOrders]  WITH CHECK ADD  CONSTRAINT [FK__PurchaseO__user___245D67DE] FOREIGN KEY([user_id])
REFERENCES [dbo].[Users] ([user_id])
ALTER TABLE [dbo].[PurchaseOrders] CHECK CONSTRAINT [FK__PurchaseO__user___245D67DE]
ALTER TABLE [dbo].[PurchaseOrders]  WITH CHECK ADD  CONSTRAINT [CK__PurchaseO__statu__2739D489] CHECK  (([status]='Cancelled' OR [status]='Completed' OR [status]='Pending'))
ALTER TABLE [dbo].[PurchaseOrders] CHECK CONSTRAINT [CK__PurchaseO__statu__2739D489]
ALTER TABLE [dbo].[PurchaseOrders]  WITH CHECK ADD  CONSTRAINT [CK__PurchaseO__total__25518C17] CHECK  (([total_amount]>=(0)))
ALTER TABLE [dbo].[PurchaseOrders] CHECK CONSTRAINT [CK__PurchaseO__total__25518C17]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[StaffShifts](
	[staff_shift_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[user_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[shift_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[work_date] [date] NOT NULL,
	[created_at] [datetime] NOT NULL,
	[check_in] [datetime] NULL,
	[check_out] [datetime] NULL,
	[total_hours] [decimal](5, 2) NULL,
 CONSTRAINT [PK__StaffShi__488620F34A83CF48] PRIMARY KEY CLUSTERED 
(
	[staff_shift_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_StaffShifts_UserDate] UNIQUE NONCLUSTERED 
(
	[user_id] ASC,
	[work_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[StaffShifts] ADD  CONSTRAINT [DF__StaffShif__creat__49C3F6B7]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[StaffShifts]  WITH CHECK ADD  CONSTRAINT [FK__StaffShif__shift__48CFD27E] FOREIGN KEY([shift_id])
REFERENCES [dbo].[Shifts] ([shift_id])
ALTER TABLE [dbo].[StaffShifts] CHECK CONSTRAINT [FK__StaffShif__shift__48CFD27E]
ALTER TABLE [dbo].[StaffShifts]  WITH CHECK ADD  CONSTRAINT [FK__StaffShif__user___47DBAE45] FOREIGN KEY([user_id])
REFERENCES [dbo].[Users] ([user_id])
ALTER TABLE [dbo].[StaffShifts] CHECK CONSTRAINT [FK__StaffShif__user___47DBAE45]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[CustomerVouchers](
	[customer_voucher_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[customer_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[voucher_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[used_at] [datetime] NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__Customer__316E65E6363341A5] PRIMARY KEY CLUSTERED 
(
	[customer_voucher_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[CustomerVouchers] ADD  CONSTRAINT [DF__CustomerV__statu__7C4F7684]  DEFAULT ('Unused') FOR [status]
ALTER TABLE [dbo].[CustomerVouchers]  WITH CHECK ADD  CONSTRAINT [FK__CustomerV__custo__7A672E12] FOREIGN KEY([customer_id])
REFERENCES [dbo].[Customers] ([customer_id])
ALTER TABLE [dbo].[CustomerVouchers] CHECK CONSTRAINT [FK__CustomerV__custo__7A672E12]
ALTER TABLE [dbo].[CustomerVouchers]  WITH CHECK ADD  CONSTRAINT [FK__CustomerV__vouch__7B5B524B] FOREIGN KEY([voucher_id])
REFERENCES [dbo].[Vouchers] ([voucher_id])
ALTER TABLE [dbo].[CustomerVouchers] CHECK CONSTRAINT [FK__CustomerV__vouch__7B5B524B]
ALTER TABLE [dbo].[CustomerVouchers]  WITH CHECK ADD  CONSTRAINT [CK__CustomerV__statu__7D439ABD] CHECK  (([status]='Expired' OR [status]='Used' OR [status]='Unused'))
ALTER TABLE [dbo].[CustomerVouchers] CHECK CONSTRAINT [CK__CustomerV__statu__7D439ABD]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Orders](
	[order_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[customer_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[user_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[source] [varchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[delivery_type] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[delivery_address] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[pager_number] [int] NULL,
	[voucher_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[discount_amount] [decimal](12, 2) NOT NULL,
	[total_amount] [decimal](12, 2) NOT NULL,
	[status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[note] [nvarchar](500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[created_at] [datetime] NOT NULL,
	[redeemed_points] [int] NULL,
 CONSTRAINT [PK__Orders__4659622951C3CCA2] PRIMARY KEY CLUSTERED 
(
	[order_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Orders] ADD  CONSTRAINT [DF__Orders__discount__04E4BC85]  DEFAULT ((0)) FOR [discount_amount]
ALTER TABLE [dbo].[Orders] ADD  CONSTRAINT [DF__Orders__created___08B54D69]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [FK__Orders__customer__00200768] FOREIGN KEY([customer_id])
REFERENCES [dbo].[Customers] ([customer_id])
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [FK__Orders__customer__00200768]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [FK__Orders__user_id__01142BA1] FOREIGN KEY([user_id])
REFERENCES [dbo].[Users] ([user_id])
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [FK__Orders__user_id__01142BA1]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [FK__Orders__voucher___03F0984C] FOREIGN KEY([voucher_id])
REFERENCES [dbo].[Vouchers] ([voucher_id])
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [FK__Orders__voucher___03F0984C]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK__Orders__delivery__02FC7413] CHECK  (([delivery_type]='Delivery' OR [delivery_type]='Pickup'))
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK__Orders__delivery__02FC7413]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK__Orders__discount__05D8E0BE] CHECK  (([discount_amount]>=(0)))
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK__Orders__discount__05D8E0BE]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK__Orders__source__02084FDA] CHECK  (([source]='POS' OR [source]='Online'))
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK__Orders__source__02084FDA]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK__Orders__status__07C12930] CHECK  (([status]='Cancelled' OR [status]='Completed' OR [status]='Delivering' OR [status]='Ready' OR [status]='Preparing' OR [status]='Confirmed' OR [status]='Pending'))
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK__Orders__status__07C12930]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK__Orders__total_am__06CD04F7] CHECK  (([total_amount]>=(0)))
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK__Orders__total_am__06CD04F7]
ALTER TABLE [dbo].[Orders]  WITH CHECK ADD  CONSTRAINT [CK_Orders_RedeemedPoints] CHECK  (([redeemed_points]>=(0)))
ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT [CK_Orders_RedeemedPoints]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[ProductReviews](
	[review_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[customer_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[product_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[rating] [int] NOT NULL,
	[comment] [nvarchar](1000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[created_at] [datetime] NOT NULL,
 CONSTRAINT [PK__ProductR__60883D90498A5451] PRIMARY KEY CLUSTERED 
(
	[review_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[ProductReviews] ADD  CONSTRAINT [DF__ProductRe__creat__40F9A68C]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[ProductReviews]  WITH CHECK ADD  CONSTRAINT [FK__ProductRe__custo__3E1D39E1] FOREIGN KEY([customer_id])
REFERENCES [dbo].[Customers] ([customer_id])
ALTER TABLE [dbo].[ProductReviews] CHECK CONSTRAINT [FK__ProductRe__custo__3E1D39E1]
ALTER TABLE [dbo].[ProductReviews]  WITH CHECK ADD  CONSTRAINT [FK__ProductRe__produ__3F115E1A] FOREIGN KEY([product_id])
REFERENCES [dbo].[Products] ([product_id])
ALTER TABLE [dbo].[ProductReviews] CHECK CONSTRAINT [FK__ProductRe__produ__3F115E1A]
ALTER TABLE [dbo].[ProductReviews]  WITH CHECK ADD  CONSTRAINT [CK__ProductRe__ratin__40058253] CHECK  (([rating]>=(1) AND [rating]<=(5)))
ALTER TABLE [dbo].[ProductReviews] CHECK CONSTRAINT [CK__ProductRe__ratin__40058253]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[PurchaseOrderDetails](
	[po_detail_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[po_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[ingredient_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[quantity] [decimal](12, 3) NOT NULL,
	[unit_price] [decimal](12, 2) NOT NULL,
	[expiry_date] [date] NULL,
	[batch_no] [nvarchar](80) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
 CONSTRAINT [PK__Purchase__9E6103B2B2ADD4A7] PRIMARY KEY CLUSTERED 
(
	[po_detail_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_PurchaseOrderDetails_PoIng] UNIQUE NONCLUSTERED 
(
	[po_id] ASC,
	[ingredient_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[PurchaseOrderDetails]  WITH CHECK ADD  CONSTRAINT [FK__PurchaseO__ingre__2CF2ADDF] FOREIGN KEY([ingredient_id])
REFERENCES [dbo].[Ingredients] ([ingredient_id])
ALTER TABLE [dbo].[PurchaseOrderDetails] CHECK CONSTRAINT [FK__PurchaseO__ingre__2CF2ADDF]
ALTER TABLE [dbo].[PurchaseOrderDetails]  WITH CHECK ADD  CONSTRAINT [FK__PurchaseO__po_id__2BFE89A6] FOREIGN KEY([po_id])
REFERENCES [dbo].[PurchaseOrders] ([po_id])
ALTER TABLE [dbo].[PurchaseOrderDetails] CHECK CONSTRAINT [FK__PurchaseO__po_id__2BFE89A6]
ALTER TABLE [dbo].[PurchaseOrderDetails]  WITH CHECK ADD  CONSTRAINT [CK__PurchaseO__quant__2DE6D218] CHECK  (([quantity]>(0)))
ALTER TABLE [dbo].[PurchaseOrderDetails] CHECK CONSTRAINT [CK__PurchaseO__quant__2DE6D218]
ALTER TABLE [dbo].[PurchaseOrderDetails]  WITH CHECK ADD  CONSTRAINT [CK__PurchaseO__unit___2EDAF651] CHECK  (([unit_price]>=(0)))
ALTER TABLE [dbo].[PurchaseOrderDetails] CHECK CONSTRAINT [CK__PurchaseO__unit___2EDAF651]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Recipe](
	[recipe_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[product_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[size_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[ingredient_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[quantity] [decimal](12, 3) NOT NULL,
	[unit] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
 CONSTRAINT [PK__Recipe__3571ED9BB1CC2C86] PRIMARY KEY CLUSTERED 
(
	[recipe_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[Recipe]  WITH CHECK ADD  CONSTRAINT [FK__Recipe__ingredie__395884C4] FOREIGN KEY([ingredient_id])
REFERENCES [dbo].[Ingredients] ([ingredient_id])
ALTER TABLE [dbo].[Recipe] CHECK CONSTRAINT [FK__Recipe__ingredie__395884C4]
ALTER TABLE [dbo].[Recipe]  WITH CHECK ADD  CONSTRAINT [FK__Recipe__product___3864608B] FOREIGN KEY([product_id])
REFERENCES [dbo].[Products] ([product_id])
ALTER TABLE [dbo].[Recipe] CHECK CONSTRAINT [FK__Recipe__product___3864608B]
ALTER TABLE [dbo].[Recipe]  WITH CHECK ADD  CONSTRAINT [FK_Recipe_ProductSize] FOREIGN KEY([product_id], [size_id])
REFERENCES [dbo].[ProductSizes] ([product_id], [size_id])
ALTER TABLE [dbo].[Recipe] CHECK CONSTRAINT [FK_Recipe_ProductSize]
ALTER TABLE [dbo].[Recipe]  WITH CHECK ADD  CONSTRAINT [CK__Recipe__quantity__3A4CA8FD] CHECK  (([quantity]>(0)))
ALTER TABLE [dbo].[Recipe] CHECK CONSTRAINT [CK__Recipe__quantity__3A4CA8FD]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[OrderDetails](
	[order_detail_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[order_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[product_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[size_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[quantity] [int] NOT NULL,
	[unit_price_snapshot] [decimal](12, 2) NOT NULL,
	[total_price_snapshot] [decimal](12, 2) NOT NULL,
	[note] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
 CONSTRAINT [PK__OrderDet__3C5A408033B55295] PRIMARY KEY CLUSTERED 
(
	[order_detail_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[OrderDetails]  WITH CHECK ADD  CONSTRAINT [FK__OrderDeta__order__0B91BA14] FOREIGN KEY([order_id])
REFERENCES [dbo].[Orders] ([order_id])
ALTER TABLE [dbo].[OrderDetails] CHECK CONSTRAINT [FK__OrderDeta__order__0B91BA14]
ALTER TABLE [dbo].[OrderDetails]  WITH CHECK ADD  CONSTRAINT [FK__OrderDeta__produ__0C85DE4D] FOREIGN KEY([product_id])
REFERENCES [dbo].[Products] ([product_id])
ALTER TABLE [dbo].[OrderDetails] CHECK CONSTRAINT [FK__OrderDeta__produ__0C85DE4D]
ALTER TABLE [dbo].[OrderDetails]  WITH CHECK ADD  CONSTRAINT [FK_OrderDetails_ProductSize] FOREIGN KEY([product_id], [size_id])
REFERENCES [dbo].[ProductSizes] ([product_id], [size_id])
ALTER TABLE [dbo].[OrderDetails] CHECK CONSTRAINT [FK_OrderDetails_ProductSize]
ALTER TABLE [dbo].[OrderDetails]  WITH CHECK ADD  CONSTRAINT [CK__OrderDeta__quant__0D7A0286] CHECK  (([quantity]>(0)))
ALTER TABLE [dbo].[OrderDetails] CHECK CONSTRAINT [CK__OrderDeta__quant__0D7A0286]
ALTER TABLE [dbo].[OrderDetails]  WITH CHECK ADD  CONSTRAINT [CK__OrderDeta__total__0F624AF8] CHECK  (([total_price_snapshot]>=(0)))
ALTER TABLE [dbo].[OrderDetails] CHECK CONSTRAINT [CK__OrderDeta__total__0F624AF8]
ALTER TABLE [dbo].[OrderDetails]  WITH CHECK ADD  CONSTRAINT [CK__OrderDeta__unit___0E6E26BF] CHECK  (([unit_price_snapshot]>=(0)))
ALTER TABLE [dbo].[OrderDetails] CHECK CONSTRAINT [CK__OrderDeta__unit___0E6E26BF]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[OrderStatusHistory](
	[history_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[order_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[old_status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[new_status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[changed_by] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[changed_at] [datetime] NOT NULL,
 CONSTRAINT [PK__OrderSta__096AA2E967C53326] PRIMARY KEY CLUSTERED 
(
	[history_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[OrderStatusHistory] ADD  CONSTRAINT [DF__OrderStat__chang__4D5F7D71]  DEFAULT (getdate()) FOR [changed_at]
ALTER TABLE [dbo].[OrderStatusHistory]  WITH CHECK ADD  CONSTRAINT [FK__OrderStat__chang__4C6B5938] FOREIGN KEY([changed_by])
REFERENCES [dbo].[Users] ([user_id])
ALTER TABLE [dbo].[OrderStatusHistory] CHECK CONSTRAINT [FK__OrderStat__chang__4C6B5938]
ALTER TABLE [dbo].[OrderStatusHistory]  WITH CHECK ADD  CONSTRAINT [FK__OrderStat__order__4B7734FF] FOREIGN KEY([order_id])
REFERENCES [dbo].[Orders] ([order_id])
ALTER TABLE [dbo].[OrderStatusHistory] CHECK CONSTRAINT [FK__OrderStat__order__4B7734FF]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[Payments](
	[payment_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[order_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[payment_method] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[amount] [decimal](12, 2) NOT NULL,
	[payment_status] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[transaction_code] [varchar](100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[paid_at] [datetime] NULL,
 CONSTRAINT [PK__Payments__ED1FC9EAE4DCB946] PRIMARY KEY CLUSTERED 
(
	[payment_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

SET ANSI_PADDING ON

CREATE UNIQUE NONCLUSTERED INDEX [UX_Payments_TransactionCode] ON [dbo].[Payments]
(
	[transaction_code] ASC
)
WHERE ([transaction_code] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
ALTER TABLE [dbo].[Payments] ADD  CONSTRAINT [DF__Payments__paymen__47A6A41B]  DEFAULT ('Pending') FOR [payment_status]
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [FK__Payments__order___44CA3770] FOREIGN KEY([order_id])
REFERENCES [dbo].[Orders] ([order_id])
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [FK__Payments__order___44CA3770]
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [CK__Payments__amount__46B27FE2] CHECK  (([amount]>=(0)))
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [CK__Payments__amount__46B27FE2]
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [CK__Payments__paymen__489AC854] CHECK  (([payment_status]='Refunded' OR [payment_status]='Failed' OR [payment_status]='Paid' OR [payment_status]='Pending'))
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [CK__Payments__paymen__489AC854]
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [CK__Payments__payment_method] CHECK  (([payment_method]='VNPay' OR [payment_method]='Banking' OR [payment_method]='Cash'))
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [CK__Payments__payment_method]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[InventoryTransactions](
	[transaction_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[ingredient_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[po_detail_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[order_detail_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[type] [varchar](20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[quantity] [decimal](12, 3) NOT NULL,
	[reason] [nvarchar](255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[created_by] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
	[created_at] [datetime] NOT NULL,
 CONSTRAINT [PK__Inventor__85C600AFFC197903] PRIMARY KEY CLUSTERED 
(
	[transaction_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[InventoryTransactions] ADD  CONSTRAINT [DF__Inventory__creat__55F4C372]  DEFAULT (getdate()) FOR [created_at]
ALTER TABLE [dbo].[InventoryTransactions]  WITH CHECK ADD  CONSTRAINT [FK__Inventory__creat__55009F39] FOREIGN KEY([created_by])
REFERENCES [dbo].[Users] ([user_id])
ALTER TABLE [dbo].[InventoryTransactions] CHECK CONSTRAINT [FK__Inventory__creat__55009F39]
ALTER TABLE [dbo].[InventoryTransactions]  WITH CHECK ADD  CONSTRAINT [FK__Inventory__ingre__503BEA1C] FOREIGN KEY([ingredient_id])
REFERENCES [dbo].[Ingredients] ([ingredient_id])
ALTER TABLE [dbo].[InventoryTransactions] CHECK CONSTRAINT [FK__Inventory__ingre__503BEA1C]
ALTER TABLE [dbo].[InventoryTransactions]  WITH CHECK ADD  CONSTRAINT [FK__Inventory__order__5224328E] FOREIGN KEY([order_detail_id])
REFERENCES [dbo].[OrderDetails] ([order_detail_id])
ALTER TABLE [dbo].[InventoryTransactions] CHECK CONSTRAINT [FK__Inventory__order__5224328E]
ALTER TABLE [dbo].[InventoryTransactions]  WITH CHECK ADD  CONSTRAINT [FK__Inventory__po_de__51300E55] FOREIGN KEY([po_detail_id])
REFERENCES [dbo].[PurchaseOrderDetails] ([po_detail_id])
ALTER TABLE [dbo].[InventoryTransactions] CHECK CONSTRAINT [FK__Inventory__po_de__51300E55]
ALTER TABLE [dbo].[InventoryTransactions]  WITH CHECK ADD  CONSTRAINT [CK__Inventory__quant__540C7B00] CHECK  (([quantity]>(0)))
ALTER TABLE [dbo].[InventoryTransactions] CHECK CONSTRAINT [CK__Inventory__quant__540C7B00]
ALTER TABLE [dbo].[InventoryTransactions]  WITH CHECK ADD  CONSTRAINT [CK__InventoryT__type__531856C7] CHECK  (([type]='ADJUSTMENT' OR [type]='OUT' OR [type]='IN'))
ALTER TABLE [dbo].[InventoryTransactions] CHECK CONSTRAINT [CK__InventoryT__type__531856C7]

SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
CREATE TABLE [dbo].[OrderDetailToppings](
	[id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[order_detail_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[topping_id] [nchar](10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
	[price_snapshot] [decimal](12, 2) NOT NULL,
	[quantity] [int] NOT NULL,
 CONSTRAINT [PK__OrderDet__3213E83F96426548] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
 CONSTRAINT [UQ_OrderDetailToppings_DetailTop] UNIQUE NONCLUSTERED 
(
	[order_detail_id] ASC,
	[topping_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF)
)

ALTER TABLE [dbo].[OrderDetailToppings]  WITH CHECK ADD  CONSTRAINT [FK__OrderDeta__order__32AB8735] FOREIGN KEY([order_detail_id])
REFERENCES [dbo].[OrderDetails] ([order_detail_id])
ALTER TABLE [dbo].[OrderDetailToppings] CHECK CONSTRAINT [FK__OrderDeta__order__32AB8735]
ALTER TABLE [dbo].[OrderDetailToppings]  WITH CHECK ADD  CONSTRAINT [FK__OrderDeta__toppi__339FAB6E] FOREIGN KEY([topping_id])
REFERENCES [dbo].[Toppings] ([topping_id])
ALTER TABLE [dbo].[OrderDetailToppings] CHECK CONSTRAINT [FK__OrderDeta__toppi__339FAB6E]
ALTER TABLE [dbo].[OrderDetailToppings]  WITH CHECK ADD  CONSTRAINT [CK__OrderDeta__price__3493CFA7] CHECK  (([price_snapshot]>=(0)))
ALTER TABLE [dbo].[OrderDetailToppings] CHECK CONSTRAINT [CK__OrderDeta__price__3493CFA7]
ALTER TABLE [dbo].[OrderDetailToppings]  WITH CHECK ADD  CONSTRAINT [CK__OrderDeta__quant__3587F3E0] CHECK  (([quantity]>(0)))
ALTER TABLE [dbo].[OrderDetailToppings] CHECK CONSTRAINT [CK__OrderDeta__quant__3587F3E0]

    -- Source table data in foreign key order.
INSERT [dbo].[Categories] ([category_id], [category_name], [description], [status]) VALUES (N'CAT01     ', N'Trà Sữa Truyền Thống', N'Các loại trà sữa cốt trà đậm vị', N'Active')
INSERT [dbo].[Categories] ([category_id], [category_name], [description], [status]) VALUES (N'CAT02     ', N'Trà Trái Cây Tươi', N'Trà hoa quả thanh nhiệt giải khát', N'Active')

INSERT [dbo].[Ingredients] ([ingredient_id], [name], [unit], [quantity_in_stock], [min_threshold], [status]) VALUES (N'ING001    ', N'Trà Đen Phúc Long', N'gram', CAST(850.000 AS Decimal(12, 3)), CAST(3000.000 AS Decimal(12, 3)), N'Active')
INSERT [dbo].[Ingredients] ([ingredient_id], [name], [unit], [quantity_in_stock], [min_threshold], [status]) VALUES (N'ING002    ', N'Bột Sữa B-one Indo', N'gram', CAST(4200.000 AS Decimal(12, 3)), CAST(5000.000 AS Decimal(12, 3)), N'Active')
INSERT [dbo].[Ingredients] ([ingredient_id], [name], [unit], [quantity_in_stock], [min_threshold], [status]) VALUES (N'ING003    ', N'Trân Châu Đen', N'gram', CAST(14500.000 AS Decimal(12, 3)), CAST(4000.000 AS Decimal(12, 3)), N'Active')
INSERT [dbo].[Ingredients] ([ingredient_id], [name], [unit], [quantity_in_stock], [min_threshold], [status]) VALUES (N'ING004    ', N'Siro Đào', N'ml', CAST(2500.000 AS Decimal(12, 3)), CAST(1000.000 AS Decimal(12, 3)), N'Active')

INSERT [dbo].[Roles] ([role_id], [role_name], [description]) VALUES (N'R01       ', N'Admin', N'Quản trị viên hệ thống')
INSERT [dbo].[Roles] ([role_id], [role_name], [description]) VALUES (N'R02       ', N'Staff', N'Nhân viên pha chế/thu ngân')
INSERT [dbo].[Roles] ([role_id], [role_name], [description]) VALUES (N'R03       ', N'Customer', N'Khách hàng thành viên')

INSERT [dbo].[Shifts] ([shift_id], [shift_name], [start_time], [end_time], [description]) VALUES (N'SH01      ', N'Ca Sáng', CAST(N'07:00:00' AS Time), CAST(N'15:00:00' AS Time), N'Ca làm việc buổi sáng')
INSERT [dbo].[Shifts] ([shift_id], [shift_name], [start_time], [end_time], [description]) VALUES (N'SH02      ', N'Ca Chiều', CAST(N'15:00:00' AS Time), CAST(N'23:00:00' AS Time), N'Ca làm việc buổi chiều tối')

INSERT [dbo].[Suppliers] ([supplier_id], [supplier_name], [contact_name], [phone], [email], [address], [status], [created_at]) VALUES (N'SUP01     ', N'Công ty TNHH Trà Phúc Long', N'Nguyễn Văn A', N'02838222333', N'phuclong@supplier.com', N'Quận 1, TP.HCM', N'Active', CAST(N'2026-11-10T17:09:55.547' AS DateTime))
INSERT [dbo].[Suppliers] ([supplier_id], [supplier_name], [contact_name], [phone], [email], [address], [status], [created_at]) VALUES (N'SUP02     ', N'Tập Đoàn Bột Sữa Indo B-One', N'John Smith', N'02839444555', N'bone@supplier.com', N'Bình Dương', N'Active', CAST(N'2026-11-10T17:09:55.547' AS DateTime))

INSERT [dbo].[Toppings] ([topping_id], [name], [price], [status]) VALUES (N'TOP01     ', N'Trân Châu Hoàng Kim', CAST(10000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[Toppings] ([topping_id], [name], [price], [status]) VALUES (N'TOP02     ', N'Trân Châu Đen', CAST(8000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[Toppings] ([topping_id], [name], [price], [status]) VALUES (N'TOP03     ', N'Kem Cheese Macchiato', CAST(12000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[Toppings] ([topping_id], [name], [price], [status]) VALUES (N'TOP04     ', N'Thạch Đào', CAST(10000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[Toppings] ([topping_id], [name], [price], [status]) VALUES (N'TOP05     ', N'Pudding Trứng', CAST(10000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[Toppings] ([topping_id], [name], [price], [status]) VALUES (N'TOP06     ', N'Trân Châu Trắng', CAST(10000.00 AS Decimal(12, 2)), N'Active')

INSERT [dbo].[Vouchers] ([voucher_id], [code], [type], [value], [min_order_amount], [start_date], [end_date], [status]) VALUES (N'VOU01     ', N'GIAMGIA10', N'Percent', CAST(10.00 AS Decimal(12, 2)), CAST(50000.00 AS Decimal(12, 2)), CAST(N'2026-01-01T00:00:00.000' AS DateTime), CAST(N'2026-12-31T00:00:00.000' AS DateTime), N'Active')
INSERT [dbo].[Vouchers] ([voucher_id], [code], [type], [value], [min_order_amount], [start_date], [end_date], [status]) VALUES (N'VOU02     ', N'FREESHIP', N'Fixed', CAST(15000.00 AS Decimal(12, 2)), CAST(40000.00 AS Decimal(12, 2)), CAST(N'2026-01-01T00:00:00.000' AS DateTime), CAST(N'2026-12-31T00:00:00.000' AS DateTime), N'Active')

INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD01     ', N'CAT01     ', N'Trà Sữa Trân Châu Hoàng Gia', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/tra_sua_chan_chau_duong_den.jpg', N'Available', N'Cốt hồng trà đậm đà kết hợp bột sữa Indo béo ngậy và trân châu đường đen')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD02     ', N'CAT01     ', N'Trà Sữa Oolong Nướng', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/o_long_sua_nuong.jpg', N'Available', N'Hương vị trà oolong sấy thơm lừng hòa quyện sữa tươi')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD03     ', N'CAT02     ', N'Trà Đào Cam Sả Tươi', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/tra_dao_cam_sa.jpg', N'Available', N'Trà thanh nhiệt kết hợp đào ngâm giòn ngọt và cam tươi')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD04     ', N'CAT01     ', N'Trà Sữa Khoai Môn Trân Châu', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/tra_sua_khoai_mon_chan_trau.jpg', N'Available', N'Hương vị khoai môn bùi béo kết hợp cùng trân châu dai ngon')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD05     ', N'CAT01     ', N'Trà Sữa Matcha Trân Châu', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/tra_sua_matcha_tran_chau.jpg', N'Available', N'Hương thơm thanh mát từ matcha Nhật Bản kết hợp cùng trân châu')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD06     ', N'CAT01     ', N'Trà Sữa Tinh Than Tre', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/tra_sua_tinh_than_tre.jpg', N'Available', N'Đồ uống độc đáo với tinh than tre thanh lọc cơ thể')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD07     ', N'CAT02     ', N'Trà Xoài Kim Cheese', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/tra_xoai_kim_chese.jpg', N'Available', N'Trà xoài tươi mát phủ lớp kem cheese mặn béo ngậy')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD08     ', N'CAT01     ', N'Khoai Môn Sữa Dừa', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/khoai_mon_sua_dua.jpg', N'Available', N'Sự hòa quyện hoàn hảo giữa khoai môn dẻo và nước cốt dừa thơm béo')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD09     ', N'CAT01     ', N'Caramel Macchiato Đá Xay', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/ca_phe_caramel_macchiato_da_xay.jpg', N'Available', N'Cà phê đá xay mát lạnh kết hợp sốt caramel ngọt ngào')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD10     ', N'CAT01     ', N'Sô Cô La Đá Xay', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/so_co_la_da_xay.jpg', N'Available', N'Sô cô la đậm vị đá xay mát lạnh giải nhiệt mùa hè')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD11     ', N'CAT01     ', N'Sô Cô La Macchiato', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/so_co_la_macchiato.jpg', N'Available', N'Sô cô la nguyên chất đậm đà phủ lớp macchiato mềm mịn')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD12     ', N'CAT01     ', N'Matcha Đá Xay Kem Tươi', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/matcha_da_xay_kem_tuoi.jpg', N'Available', N'Matcha nguyên chất đá xay mát lạnh phủ kem tươi béo ngậy')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD13     ', N'CAT02     ', N'Matcha Dâu Tây Latte', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/matcha_dau_tay_latte.jpg', N'Available', N'Sự kết hợp đẹp mắt và ngon miệng giữa matcha và mứt dâu tây tươi')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD14     ', N'CAT01     ', N'Matcha Latte Oreo', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/matcha_latte_oreo.jpg', N'Available', N'Matcha latte kết hợp vụn bánh oreo giòn rụm lạ miệng')
INSERT [dbo].[Products] ([product_id], [category_id], [name], [base_price], [image_url], [status], [description]) VALUES (N'PRD15     ', N'CAT02     ', N'Strawberry Latte', CAST(0.00 AS Decimal(12, 2)), N'~/Assets/strawberry_latte.jpg', N'Available', N'Sữa tươi thanh trùng kết hợp cùng mứt dâu tây chua ngọt mát lành')

INSERT [dbo].[Users] ([user_id], [role_id], [username], [password], [full_name], [email], [phone], [status], [created_at]) VALUES (N'U01       ', N'R01       ', N'admin_ky', N'123456', N'Nguyễn Tấn Kỳ', N'ky@gmail.com', N'0909123456', N'Active', CAST(N'2026-11-10T17:09:55.543' AS DateTime))
INSERT [dbo].[Users] ([user_id], [role_id], [username], [password], [full_name], [email], [phone], [status], [created_at]) VALUES (N'U02       ', N'R02       ', N'nhanvien1', N'123456', N'Trần Văn Nhân Viên', N'nv1@gmail.com', N'0909654321', N'Active', CAST(N'2026-11-10T17:09:55.543' AS DateTime))
INSERT [dbo].[Users] ([user_id], [role_id], [username], [password], [full_name], [email], [phone], [status], [created_at]) VALUES (N'U04       ', N'R03       ', N'khachhang1', N'123456', N'Lê Thị Khách Hàng', N'khachhang1@gmail.com', N'0912345678', N'Active', CAST(N'2026-11-10T17:09:55.543' AS DateTime))

INSERT [dbo].[Customers] ([customer_id], [user_id], [full_name], [phone], [email], [birthday], [loyalty_point], [created_at]) VALUES (N'CUS01     ', N'U04       ', N'Lê Thị Khách Hàng', N'0912345678', N'khachhang@gmail.com', CAST(N'2003-05-12' AS Date), 150, CAST(N'2026-11-10T17:09:55.547' AS DateTime))
INSERT [dbo].[Customers] ([customer_id], [user_id], [full_name], [phone], [email], [birthday], [loyalty_point], [created_at]) VALUES (N'CUS02     ', NULL, N'Phạm Văn Test', N'0987654321', N'test@gmail.com', CAST(N'2001-08-20' AS Date), 30, CAST(N'2026-11-10T17:09:55.547' AS DateTime))

SET IDENTITY_INSERT [dbo].[Favorites] ON 

INSERT [dbo].[Favorites] ([Id], [UserId], [ProductId], [CreatedAt]) VALUES (4, N'U04       ', N'PRD03     ', CAST(N'2026-11-25T23:02:50.757' AS DateTime))
INSERT [dbo].[Favorites] ([Id], [UserId], [ProductId], [CreatedAt]) VALUES (5, N'U04       ', N'PRD04     ', CAST(N'2026-11-26T22:13:28.603' AS DateTime))
SET IDENTITY_INSERT [dbo].[Favorites] OFF

SET IDENTITY_INSERT [dbo].[Notifications] ON 

INSERT [dbo].[Notifications] ([Id], [UserId], [Title], [Message], [Type], [ReferenceId], [ReferenceType], [ReadAt], [CreatedAt]) VALUES (1, N'U04       ', N'Chào mừng bạn đến với LumiTea!', N'Khám phá thực đơn trà sữa thơm ngon đậm vị và nhiều món topping hấp dẫn ngay hôm nay.', N'System', NULL, NULL, NULL, CAST(N'2026-11-25T22:22:21.943' AS DateTime))
INSERT [dbo].[Notifications] ([Id], [UserId], [Title], [Message], [Type], [ReferenceId], [ReferenceType], [ReadAt], [CreatedAt]) VALUES (2, N'U04       ', N'Tặng bạn ưu đãi thành viên mới', N'Nhập mã LUMINEW tại giỏ hàng để được giảm ngay 15% cho đơn hàng đầu tiên của bạn.', N'Promotion', N'LUMINEW', N'Voucher', NULL, CAST(N'2026-11-25T22:22:22.263' AS DateTime))
INSERT [dbo].[Notifications] ([Id], [UserId], [Title], [Message], [Type], [ReferenceId], [ReferenceType], [ReadAt], [CreatedAt]) VALUES (3, N'U02       ', N'Chào mừng đến trang Quản trị LumiTea!', N'Hệ thống vận hành LumiTea đã sẵn sàng. Bạn có thể theo dõi đơn hàng, quản lý kho và nhân sự tại đây.', N'System', NULL, NULL, NULL, CAST(N'2026-11-26T22:14:27.480' AS DateTime))
INSERT [dbo].[Notifications] ([Id], [UserId], [Title], [Message], [Type], [ReferenceId], [ReferenceType], [ReadAt], [CreatedAt]) VALUES (5, N'U01       ', N'Chào mừng đến trang Quản trị LumiTea!', N'Hệ thống vận hành LumiTea đã sẵn sàng. Bạn có thể theo dõi đơn hàng, quản lý kho và nhân sự tại đây.', N'System', NULL, NULL, NULL, CAST(N'2026-11-26T22:14:32.867' AS DateTime))
SET IDENTITY_INSERT [dbo].[Notifications] OFF

INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'PS3777f619', N'PRD06     ', N'S', CAST(40023.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'PS6ff90071', N'PRD01     ', N'S', CAST(41000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L01    ', N'PRD01     ', N'Size L', CAST(41000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L02    ', N'PRD02     ', N'Size L', CAST(44000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L03    ', N'PRD03     ', N'Size L', CAST(37000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L04    ', N'PRD04     ', N'Size L', CAST(44000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L05    ', N'PRD05     ', N'Size L', CAST(44000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L06    ', N'PRD06     ', N'Size L', CAST(46000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L07    ', N'PRD07     ', N'Size L', CAST(51000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L08    ', N'PRD08     ', N'Size L', CAST(46000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L09    ', N'PRD09     ', N'Size L', CAST(54000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L10    ', N'PRD10     ', N'Size L', CAST(51000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L11    ', N'PRD11     ', N'Size L', CAST(51000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L12    ', N'PRD12     ', N'Size L', CAST(54000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L13    ', N'PRD13     ', N'Size L', CAST(51000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L14    ', N'PRD14     ', N'Size L', CAST(51000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_L15    ', N'PRD15     ', N'Size L', CAST(48000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M01    ', N'PRD01     ', N'Size M', CAST(35018.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M02    ', N'PRD02     ', N'Size M', CAST(38000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M03    ', N'PRD03     ', N'Size M', CAST(32000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M04    ', N'PRD04     ', N'Size M', CAST(38000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M05    ', N'PRD05     ', N'Size M', CAST(38000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M06    ', N'PRD06     ', N'Size M', CAST(40000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M07    ', N'PRD07     ', N'Size M', CAST(45000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M08    ', N'PRD08     ', N'Size M', CAST(40000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M09    ', N'PRD09     ', N'Size M', CAST(48000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M10    ', N'PRD10     ', N'Size M', CAST(45000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M11    ', N'PRD11     ', N'Size M', CAST(45000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M12    ', N'PRD12     ', N'Size M', CAST(48000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M13    ', N'PRD13     ', N'Size M', CAST(45000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M14    ', N'PRD14     ', N'Size M', CAST(45000.00 AS Decimal(12, 2)), N'Active')
INSERT [dbo].[ProductSizes] ([size_id], [product_id], [size_name], [price_add], [status]) VALUES (N'SZ_M15    ', N'PRD15     ', N'Size M', CAST(42000.00 AS Decimal(12, 2)), N'Active')

INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT16      ', N'PRD04     ', N'TOP01     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT17      ', N'PRD04     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT18      ', N'PRD04     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT19      ', N'PRD04     ', N'TOP06     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT20      ', N'PRD05     ', N'TOP01     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT21      ', N'PRD05     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT22      ', N'PRD05     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT23      ', N'PRD05     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT24      ', N'PRD06     ', N'TOP01     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT25      ', N'PRD06     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT26      ', N'PRD06     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT27      ', N'PRD06     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT28      ', N'PRD07     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT29      ', N'PRD07     ', N'TOP04     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT30      ', N'PRD07     ', N'TOP06     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT31      ', N'PRD08     ', N'TOP01     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT32      ', N'PRD08     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT33      ', N'PRD08     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT34      ', N'PRD08     ', N'TOP06     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT35      ', N'PRD09     ', N'TOP01     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT36      ', N'PRD09     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT37      ', N'PRD09     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT38      ', N'PRD10     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT39      ', N'PRD10     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT40      ', N'PRD10     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT41      ', N'PRD11     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT42      ', N'PRD11     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT43      ', N'PRD11     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT44      ', N'PRD12     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT45      ', N'PRD12     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT46      ', N'PRD12     ', N'TOP06     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT47      ', N'PRD13     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT48      ', N'PRD13     ', N'TOP04     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT49      ', N'PRD13     ', N'TOP06     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT50      ', N'PRD14     ', N'TOP02     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT51      ', N'PRD14     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT52      ', N'PRD14     ', N'TOP05     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT53      ', N'PRD15     ', N'TOP03     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT54      ', N'PRD15     ', N'TOP04     ', 1)
INSERT [dbo].[ProductToppings] ([id], [product_id], [topping_id], [is_allowed]) VALUES (N'PT55      ', N'PRD15     ', N'TOP06     ', 1)

INSERT [dbo].[PurchaseOrders] ([po_id], [supplier_id], [user_id], [total_amount], [status], [created_at]) VALUES (N'PO001     ', N'SUP01     ', N'U01       ', CAST(1500000.00 AS Decimal(12, 2)), N'Completed', CAST(N'2026-08-15T08:30:00.000' AS DateTime))
INSERT [dbo].[PurchaseOrders] ([po_id], [supplier_id], [user_id], [total_amount], [status], [created_at]) VALUES (N'PO002     ', N'SUP02     ', N'U01       ', CAST(2800000.00 AS Decimal(12, 2)), N'Completed', CAST(N'2026-09-01T10:00:00.000' AS DateTime))



INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD110345EE', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(52000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:59:22.807' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD17111DA4', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(103000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:45:10.597' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD2E61927E', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(96000.00 AS Decimal(12, 2)), N'Confirmed', N'', CAST(N'2026-11-10T22:57:10.213' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD3115DAAF', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T23:05:56.950' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD3C4C43D5', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(129000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:13:18.833' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD69440591', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:46:02.830' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD72D2111E', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T23:06:34.580' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'OD7F77C227', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T23:04:37.423' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ODCA4DE215', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(86000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:11:40.970' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ODD053A201', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(52000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:23:01.227' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ODEC63B763', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(103000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:27:17.887' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ODF06B3618', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'', CAST(N'2026-11-10T22:52:14.827' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ODF21AB5EF', N'CUS01     ', N'U04       ', N'Online', N'Delivery', N'33 sơn kỳ', NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(59000.00 AS Decimal(12, 2)), N'Confirmed', N'', CAST(N'2026-11-10T23:07:02.790' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ORD001    ', N'CUS01     ', N'U04       ', N'Online', N'Pickup', NULL, NULL, N'VOU01     ', CAST(11400.00 AS Decimal(12, 2)), CAST(102600.00 AS Decimal(12, 2)), N'Completed', N'Khách đến lấy tại cửa hàng', CAST(N'2026-11-01T09:30:00.000' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ORD002    ', N'CUS02     ', NULL, N'Online', N'Delivery', NULL, NULL, N'VOU02     ', CAST(15000.00 AS Decimal(12, 2)), CAST(60000.00 AS Decimal(12, 2)), N'Delivering', N'Giao hàng tận nhà', CAST(N'2026-11-02T10:15:00.000' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ORD003    ', N'CUS02     ', N'U02       ', N'POS', N'Pickup', NULL, NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(79000.00 AS Decimal(12, 2)), N'Completed', N'Khách mua trực tiếp tại quầy', CAST(N'2026-11-02T14:20:00.000' AS DateTime), NULL)
INSERT [dbo].[Orders] ([order_id], [customer_id], [user_id], [source], [delivery_type], [delivery_address], [pager_number], [voucher_id], [discount_amount], [total_amount], [status], [note], [created_at], [redeemed_points]) VALUES (N'ORD004    ', N'CUS01     ', N'U04       ', N'Online', N'Delivery', NULL, NULL, NULL, CAST(0.00 AS Decimal(12, 2)), CAST(64000.00 AS Decimal(12, 2)), N'Pending', N'Vui lòng giao trước 18 giờ', CAST(N'2026-11-03T15:00:00.000' AS DateTime), NULL)


INSERT [dbo].[PurchaseOrderDetails] ([po_detail_id], [po_id], [ingredient_id], [quantity], [unit_price], [expiry_date], [batch_no]) VALUES (N'POD01     ', N'PO001     ', N'ING001    ', CAST(850.000 AS Decimal(12, 3)), CAST(1500.00 AS Decimal(12, 2)), CAST(N'2026-11-18' AS Date), NULL)
INSERT [dbo].[PurchaseOrderDetails] ([po_detail_id], [po_id], [ingredient_id], [quantity], [unit_price], [expiry_date], [batch_no]) VALUES (N'POD02     ', N'PO002     ', N'ING002    ', CAST(4200.000 AS Decimal(12, 3)), CAST(650.00 AS Decimal(12, 2)), CAST(N'2026-12-15' AS Date), NULL)
INSERT [dbo].[PurchaseOrderDetails] ([po_detail_id], [po_id], [ingredient_id], [quantity], [unit_price], [expiry_date], [batch_no]) VALUES (N'POD03     ', N'PO002     ', N'ING003    ', CAST(14500.000 AS Decimal(12, 3)), CAST(40.00 AS Decimal(12, 2)), CAST(N'2027-04-15' AS Date), NULL)

INSERT [dbo].[Recipe] ([recipe_id], [product_id], [size_id], [ingredient_id], [quantity], [unit]) VALUES (N'RCP001    ', N'PRD01     ', N'SZ_M01    ', N'ING001    ', CAST(100.000 AS Decimal(12, 3)), N'gram')
INSERT [dbo].[Recipe] ([recipe_id], [product_id], [size_id], [ingredient_id], [quantity], [unit]) VALUES (N'RCP002    ', N'PRD01     ', N'SZ_M01    ', N'ING002    ', CAST(30.000 AS Decimal(12, 3)), N'gram')
INSERT [dbo].[Recipe] ([recipe_id], [product_id], [size_id], [ingredient_id], [quantity], [unit]) VALUES (N'RCP003    ', N'PRD01     ', N'SZ_M01    ', N'ING003    ', CAST(50.000 AS Decimal(12, 3)), N'gram')

INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT001CB839', N'OD7F77C227', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT0541F447', N'OD2E61927E', N'PRD03     ', N'SZ_L03    ', 1, CAST(37000.00 AS Decimal(12, 2)), CAST(37000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT121F14C5', N'ODEC63B763', N'PRD02     ', N'SZ_L02    ', 2, CAST(44000.00 AS Decimal(12, 2)), CAST(88000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT28D19A33', N'OD3115DAAF', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT569EF56C', N'OD72D2111E', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT84FEFAB8', N'ODD053A201', N'PRD03     ', N'SZ_L03    ', 1, CAST(37000.00 AS Decimal(12, 2)), CAST(37000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT8BFF3E12', N'OD2E61927E', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT8E4C2ADC', N'OD3C4C43D5', N'PRD02     ', N'SZ_M02    ', 3, CAST(38000.00 AS Decimal(12, 2)), CAST(114000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DT8ED38192', N'OD110345EE', N'PRD03     ', N'SZ_L03    ', 1, CAST(37000.00 AS Decimal(12, 2)), CAST(37000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DTB8EAF8EE', N'OD69440591', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DTC6F4E83C', N'ODF21AB5EF', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DTCDC47C5F', N'OD17111DA4', N'PRD02     ', N'SZ_L02    ', 2, CAST(44000.00 AS Decimal(12, 2)), CAST(88000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DTDCDADE04', N'ODF06B3618', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'DTE7B820A6', N'ODCA4DE215', N'PRD11     ', N'SZ_L11    ', 1, CAST(51000.00 AS Decimal(12, 2)), CAST(71000.00 AS Decimal(12, 2)), N'')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD001     ', N'ORD001    ', N'PRD01     ', N'SZ_L01    ', 2, CAST(41000.00 AS Decimal(12, 2)), CAST(82000.00 AS Decimal(12, 2)), N'Ít đá')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD002     ', N'ORD001    ', N'PRD03     ', N'SZ_M03    ', 1, CAST(32000.00 AS Decimal(12, 2)), CAST(32000.00 AS Decimal(12, 2)), N'Không đường')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD003     ', N'ORD002    ', N'PRD02     ', N'SZ_M02    ', 1, CAST(38000.00 AS Decimal(12, 2)), CAST(38000.00 AS Decimal(12, 2)), N'Bình thường')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD004     ', N'ORD002    ', N'PRD03     ', N'SZ_L03    ', 1, CAST(37000.00 AS Decimal(12, 2)), CAST(37000.00 AS Decimal(12, 2)), N'Ít ngọt')
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD005     ', N'ORD003    ', N'PRD01     ', N'SZ_M01    ', 1, CAST(35000.00 AS Decimal(12, 2)), CAST(35000.00 AS Decimal(12, 2)), NULL)
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD006     ', N'ORD003    ', N'PRD02     ', N'SZ_L02    ', 1, CAST(44000.00 AS Decimal(12, 2)), CAST(44000.00 AS Decimal(12, 2)), NULL)
INSERT [dbo].[OrderDetails] ([order_detail_id], [order_id], [product_id], [size_id], [quantity], [unit_price_snapshot], [total_price_snapshot], [note]) VALUES (N'OD007     ', N'ORD004    ', N'PRD03     ', N'SZ_M03    ', 2, CAST(32000.00 AS Decimal(12, 2)), CAST(64000.00 AS Decimal(12, 2)), N'Ít đá')

INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H001      ', N'ORD001    ', NULL, N'Pending', N'U02       ', CAST(N'2026-11-01T09:30:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H002      ', N'ORD001    ', N'Pending', N'Confirmed', N'U02       ', CAST(N'2026-11-01T09:32:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H003      ', N'ORD001    ', N'Confirmed', N'Preparing', N'U02       ', CAST(N'2026-11-01T09:35:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H004      ', N'ORD001    ', N'Preparing', N'Ready', N'U02       ', CAST(N'2026-11-01T09:45:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H005      ', N'ORD001    ', N'Ready', N'Completed', N'U02       ', CAST(N'2026-11-01T09:50:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H006      ', N'ORD002    ', NULL, N'Pending', N'U02       ', CAST(N'2026-11-02T10:15:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H007      ', N'ORD002    ', N'Pending', N'Confirmed', N'U02       ', CAST(N'2026-11-02T10:20:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H008      ', N'ORD002    ', N'Confirmed', N'Preparing', N'U02       ', CAST(N'2026-11-02T10:25:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H009      ', N'ORD002    ', N'Preparing', N'Ready', N'U02       ', CAST(N'2026-11-02T10:40:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H010      ', N'ORD002    ', N'Ready', N'Delivering', N'U02       ', CAST(N'2026-11-02T10:45:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H011      ', N'ORD003    ', NULL, N'Pending', N'U02       ', CAST(N'2026-11-02T14:20:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H012      ', N'ORD003    ', N'Pending', N'Completed', N'U02       ', CAST(N'2026-11-02T14:30:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'H013      ', N'ORD004    ', NULL, N'Pending', NULL, CAST(N'2026-11-03T15:00:00.000' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS01DF8985', N'ODF21AB5EF', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T23:07:02.790' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS1F3C030A', N'ODCA4DE215', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:11:40.973' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS37FCD24D', N'OD2E61927E', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:57:10.293' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS44423F03', N'OD72D2111E', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T23:06:34.580' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS4C6D1C6C', N'ODF06B3618', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:52:14.920' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS79B2377E', N'ODD053A201', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:23:01.230' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS826F73B2', N'OD69440591', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:46:02.833' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS867595C9', N'ODEC63B763', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:27:17.967' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HS8AD3655E', N'OD17111DA4', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:45:10.683' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HSA25DC2CD', N'OD2E61927E', N'Pending', N'Confirmed', N'U04       ', CAST(N'2026-11-10T22:57:49.233' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HSB5C30437', N'OD3115DAAF', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T23:05:56.953' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HSD05069B8', N'OD110345EE', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:59:22.810' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HSE352BE1B', N'ODF21AB5EF', N'Pending', N'Confirmed', NULL, CAST(N'2026-11-10T23:07:09.757' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HSEF27C3F2', N'OD7F77C227', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T23:04:37.490' AS DateTime))
INSERT [dbo].[OrderStatusHistory] ([history_id], [order_id], [old_status], [new_status], [changed_by], [changed_at]) VALUES (N'HSF7EFA4FA', N'OD3C4C43D5', NULL, N'Pending', N'U04       ', CAST(N'2026-11-10T22:13:18.837' AS DateTime))

INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY123405A', N'ODCA4DE215', N'Cash', CAST(86000.00 AS Decimal(12, 2)), N'Pending', N'TXN_ODCA4DE215_221140', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY172006D', N'OD7F77C227', N'VNPay', CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD7F77C227_230437', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY208D8F2', N'ODF06B3618', N'VNPay', CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'TXN_ODF06B3618_225214', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY3EC7C95', N'OD3C4C43D5', N'Banking', CAST(129000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD3C4C43D5_221318', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY3FDCBA4', N'OD3115DAAF', N'Cash', CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD3115DAAF_230556', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY4564BEE', N'OD110345EE', N'VNPay', CAST(52000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD110345EE_225922', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY4BC54A1', N'OD17111DA4', N'VNPay', CAST(103000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD17111DA4_224510', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY4E0EACA', N'OD2E61927E', N'VNPay', CAST(96000.00 AS Decimal(12, 2)), N'Paid', N'VNP1573214', CAST(N'2026-11-10T22:57:49.233' AS DateTime))
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY59A35F4', N'ODEC63B763', N'VNPay', CAST(103000.00 AS Decimal(12, 2)), N'Pending', N'TXN_ODEC63B763_222717', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAY7C00059', N'OD69440591', N'VNPay', CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD69440591_224602', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAYA6AA8C2', N'ODF21AB5EF', N'Banking', CAST(59000.00 AS Decimal(12, 2)), N'Paid', N'VNQ-541335', CAST(N'2026-11-10T23:07:09.757' AS DateTime))
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAYD0445B2', N'OD72D2111E', N'Cash', CAST(59000.00 AS Decimal(12, 2)), N'Pending', N'TXN_OD72D2111E_230634', NULL)
INSERT [dbo].[Payments] ([payment_id], [order_id], [payment_method], [amount], [payment_status], [transaction_code], [paid_at]) VALUES (N'PAYED57231', N'ODD053A201', N'VNPay', CAST(52000.00 AS Decimal(12, 2)), N'Pending', N'TXN_ODD053A201_222301', NULL)


INSERT [dbo].[OrderDetailToppings] ([id], [order_detail_id], [topping_id], [price_snapshot], [quantity]) VALUES (N'TP1B9237B9', N'DTE7B820A6', N'TOP02     ', CAST(8000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[OrderDetailToppings] ([id], [order_detail_id], [topping_id], [price_snapshot], [quantity]) VALUES (N'TPA035AEF1', N'DTE7B820A6', N'TOP03     ', CAST(12000.00 AS Decimal(12, 2)), 1)

    -- Danh mục kích thước dùng chung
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
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    ;THROW;
END CATCH;
GO

SET NOEXEC OFF;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Warehouses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Warehouses (
        id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Warehouses PRIMARY KEY,
        name nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT UQ_Warehouses_Name UNIQUE
    );

    INSERT dbo.Warehouses (name) VALUES
        (N'Kho Chính - Trụ sở Quận 1'),
        (N'Kho Topping & Bột Nguyên Liệu'),
        (N'Kho Lạnh (Sữa tươi & Cream)'),
        (N'Kho Bao Bì & Muỗng Ly');
END;

IF COL_LENGTH(N'dbo.PurchaseOrders', N'warehouse_id') IS NULL
    ALTER TABLE dbo.PurchaseOrders ADD warehouse_id int NULL;

IF OBJECT_ID(N'dbo.FK_PurchaseOrders_Warehouses', N'F') IS NULL
    ALTER TABLE dbo.PurchaseOrders ADD CONSTRAINT FK_PurchaseOrders_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id);

COMMIT TRANSACTION;
GO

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

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Warehouses', N'U') IS NULL
BEGIN
    EXEC(N'CREATE TABLE dbo.Warehouses (
        id int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Warehouses PRIMARY KEY,
        name nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT UQ_Warehouses_Name UNIQUE
    )');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Warehouses WHERE name = N'Kho Chính - Trụ sở Quận 1')
    INSERT dbo.Warehouses (name) VALUES (N'Kho Chính - Trụ sở Quận 1');

DECLARE @MainWarehouseId int =
    (SELECT TOP (1) id FROM dbo.Warehouses WHERE name = N'Kho Chính - Trụ sở Quận 1' ORDER BY id);

IF COL_LENGTH(N'dbo.PurchaseOrders', N'warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.PurchaseOrders ADD warehouse_id int NULL');

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PurchaseOrders_Warehouses')
    EXEC(N'ALTER TABLE dbo.PurchaseOrders ADD CONSTRAINT FK_PurchaseOrders_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id)');

EXEC sys.sp_executesql
    N'UPDATE dbo.PurchaseOrders SET warehouse_id = @warehouseId WHERE warehouse_id IS NULL AND status = ''Pending''',
    N'@warehouseId int', @MainWarehouseId;

IF COL_LENGTH(N'dbo.Orders', N'warehouse_id') IS NULL
BEGIN
    DECLARE @AddOrderWarehouseSql nvarchar(max) =
        N'ALTER TABLE dbo.Orders ADD warehouse_id int NOT NULL CONSTRAINT DF_Orders_WarehouseId DEFAULT (' +
        CONVERT(nvarchar(12), @MainWarehouseId) + N') WITH VALUES';
    EXEC(@AddOrderWarehouseSql);
END
ELSE
BEGIN
    EXEC sys.sp_executesql
        N'UPDATE dbo.Orders SET warehouse_id = @warehouseId WHERE warehouse_id IS NULL',
        N'@warehouseId int', @MainWarehouseId;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Orders') AND name = N'warehouse_id' AND is_nullable = 1)
        EXEC(N'ALTER TABLE dbo.Orders ALTER COLUMN warehouse_id int NOT NULL');

    IF NOT EXISTS (
        SELECT 1 FROM sys.default_constraints dc
        INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
        WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Orders') AND c.name = N'warehouse_id')
    BEGIN
        DECLARE @AddOrderWarehouseDefaultSql nvarchar(max) =
            N'ALTER TABLE dbo.Orders ADD CONSTRAINT DF_Orders_WarehouseId DEFAULT (' +
            CONVERT(nvarchar(12), @MainWarehouseId) + N') FOR warehouse_id';
        EXEC(@AddOrderWarehouseDefaultSql);
    END;
END;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_Warehouses')
    EXEC(N'ALTER TABLE dbo.Orders ADD CONSTRAINT FK_Orders_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id)');

IF OBJECT_ID(N'dbo.WarehouseIngredientStocks', N'U') IS NULL
BEGIN
    EXEC(N'CREATE TABLE dbo.WarehouseIngredientStocks (
        warehouse_id int NOT NULL,
        ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        quantity_in_stock decimal(12, 3) NOT NULL CONSTRAINT DF_WarehouseIngredientStocks_Quantity DEFAULT (0),
        CONSTRAINT PK_WarehouseIngredientStocks PRIMARY KEY (warehouse_id, ingredient_id),
        CONSTRAINT CK_WarehouseIngredientStocks_Quantity CHECK (quantity_in_stock >= 0),
        CONSTRAINT FK_WarehouseIngredientStocks_Warehouses FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id),
        CONSTRAINT FK_WarehouseIngredientStocks_Ingredients FOREIGN KEY (ingredient_id) REFERENCES dbo.Ingredients (ingredient_id)
    )');

    EXEC sys.sp_executesql
        N'INSERT dbo.WarehouseIngredientStocks (warehouse_id, ingredient_id, quantity_in_stock)
          SELECT @warehouseId, ingredient_id, quantity_in_stock FROM dbo.Ingredients WHERE quantity_in_stock > 0',
        N'@warehouseId int', @MainWarehouseId;
END;

IF COL_LENGTH(N'dbo.InventoryTransactions', N'warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.InventoryTransactions ADD warehouse_id int NULL');

EXEC sys.sp_executesql
    N'UPDATE tx SET warehouse_id = COALESCE(po.warehouse_id, @warehouseId)
      FROM dbo.InventoryTransactions tx
      LEFT JOIN dbo.PurchaseOrderDetails detail ON detail.po_detail_id = tx.po_detail_id
      LEFT JOIN dbo.PurchaseOrders po ON po.po_id = detail.po_id
      WHERE tx.warehouse_id IS NULL',
    N'@warehouseId int', @MainWarehouseId;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_InventoryTransactions_Warehouses')
    EXEC(N'ALTER TABLE dbo.InventoryTransactions ADD CONSTRAINT FK_InventoryTransactions_Warehouses
        FOREIGN KEY (warehouse_id) REFERENCES dbo.Warehouses (id)');

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.InventoryTransactions') AND name = N'warehouse_id' AND is_nullable = 1)
    EXEC(N'ALTER TABLE dbo.InventoryTransactions ALTER COLUMN warehouse_id int NOT NULL');

COMMIT TRANSACTION;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Ingredients', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Ingredients ADD issue_warehouse_id int NULL');

IF OBJECT_ID(N'dbo.FK_Ingredients_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Ingredients ADD CONSTRAINT FK_Ingredients_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

IF COL_LENGTH(N'dbo.Orders', N'stock_consumed_at') IS NULL
BEGIN
    EXEC(N'ALTER TABLE dbo.Orders ADD stock_consumed_at datetime NULL');

    EXEC(N'UPDATE o SET stock_consumed_at = used.last_issue
        FROM dbo.Orders o
        JOIN (
            SELECT d.order_id, MAX(i.created_at) AS last_issue
            FROM dbo.InventoryTransactions i
            JOIN dbo.OrderDetails d ON d.order_detail_id = i.order_detail_id
            WHERE i.type = ''OUT''
            GROUP BY d.order_id
        ) used ON used.order_id = o.order_id');
END;

COMMIT TRANSACTION;
GO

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

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.OrderStockReservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderStockReservations (
        transaction_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT PK_OrderStockReservations PRIMARY KEY,
        order_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        order_detail_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        warehouse_id int NOT NULL,
        ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        quantity decimal(12, 3) NOT NULL CONSTRAINT CK_OrderStockReservations_Quantity CHECK (quantity > 0),
        reason nvarchar(255) NOT NULL,
        expires_at_utc datetime2(0) NULL,
        CONSTRAINT FK_OrderStockReservations_Order FOREIGN KEY (order_id) REFERENCES dbo.Orders(order_id),
        CONSTRAINT FK_OrderStockReservations_OrderDetail FOREIGN KEY (order_detail_id) REFERENCES dbo.OrderDetails(order_detail_id),
        CONSTRAINT FK_OrderStockReservations_WarehouseStock FOREIGN KEY (warehouse_id, ingredient_id)
            REFERENCES dbo.WarehouseIngredientStocks(warehouse_id, ingredient_id)
    );

    CREATE INDEX IX_OrderStockReservations_Order ON dbo.OrderStockReservations(order_id);
    CREATE INDEX IX_OrderStockReservations_Stock ON dbo.OrderStockReservations(warehouse_id, ingredient_id, expires_at_utc)
        INCLUDE (order_id, quantity);
END;

COMMIT TRANSACTION;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.WarehouseIngredientLots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseIngredientLots (
        lot_id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_WarehouseIngredientLots PRIMARY KEY,
        warehouse_id int NOT NULL,
        ingredient_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        po_detail_id nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
        source_lot_id int NULL,
        batch_no nvarchar(80) NULL,
        expiry_date date NULL,
        quantity_remaining decimal(12,3) NOT NULL,
        created_at datetime NOT NULL CONSTRAINT DF_WarehouseIngredientLots_CreatedAt DEFAULT (GETDATE()),
        verified_by nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
        CONSTRAINT CK_WarehouseIngredientLots_Quantity CHECK (quantity_remaining >= 0),
        CONSTRAINT CK_WarehouseIngredientLots_Batch CHECK (
            (batch_no IS NULL AND expiry_date IS NULL) OR (batch_no IS NOT NULL AND expiry_date IS NOT NULL)),
        CONSTRAINT FK_WarehouseIngredientLots_Stock FOREIGN KEY (warehouse_id, ingredient_id)
            REFERENCES dbo.WarehouseIngredientStocks(warehouse_id, ingredient_id),
        CONSTRAINT FK_WarehouseIngredientLots_PurchaseDetail FOREIGN KEY (po_detail_id)
            REFERENCES dbo.PurchaseOrderDetails(po_detail_id),
        CONSTRAINT FK_WarehouseIngredientLots_Source FOREIGN KEY (source_lot_id)
            REFERENCES dbo.WarehouseIngredientLots(lot_id),
        CONSTRAINT FK_WarehouseIngredientLots_VerifiedBy FOREIGN KEY (verified_by) REFERENCES dbo.Users(user_id)
    );

    CREATE INDEX IX_WarehouseIngredientLots_Stock
        ON dbo.WarehouseIngredientLots (warehouse_id, ingredient_id, expiry_date, lot_id) INCLUDE (quantity_remaining);
    CREATE UNIQUE INDEX UX_WarehouseIngredientLots_PurchaseDetail
        ON dbo.WarehouseIngredientLots (po_detail_id) WHERE po_detail_id IS NOT NULL;
    CREATE UNIQUE INDEX UX_WarehouseIngredientLots_VerifiedBatch
        ON dbo.WarehouseIngredientLots (source_lot_id, batch_no, expiry_date) WHERE source_lot_id IS NOT NULL;

    -- Past issues were tracked by ingredient only, so the balance cannot be attributed to specific batches.
    INSERT dbo.WarehouseIngredientLots (warehouse_id, ingredient_id, quantity_remaining)
    SELECT warehouse_id, ingredient_id, quantity_in_stock
    FROM dbo.WarehouseIngredientStocks
    WHERE quantity_in_stock > 0;
END;

IF COL_LENGTH(N'dbo.InventoryTransactions', N'lot_id') IS NULL
    ALTER TABLE dbo.InventoryTransactions ADD lot_id int NULL
        CONSTRAINT FK_InventoryTransactions_Lot REFERENCES dbo.WarehouseIngredientLots(lot_id);

COMMIT TRANSACTION;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.UQ_PurchaseOrderDetails_PoIng', N'UQ') IS NOT NULL
    ALTER TABLE dbo.PurchaseOrderDetails DROP CONSTRAINT UQ_PurchaseOrderDetails_PoIng;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.PurchaseOrderDetails') AND name = N'IX_PurchaseOrderDetails_PurchaseOrder')
    CREATE INDEX IX_PurchaseOrderDetails_PurchaseOrder ON dbo.PurchaseOrderDetails(po_id);

COMMIT TRANSACTION;
GO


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

GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseTransfers (
        transfer_id uniqueidentifier NOT NULL CONSTRAINT PK_WarehouseTransfers PRIMARY KEY,
        transfer_number int IDENTITY(1,1) NOT NULL CONSTRAINT UQ_WarehouseTransfers_Number UNIQUE,
        source_warehouse_id int NOT NULL REFERENCES dbo.Warehouses(id),
        destination_warehouse_id int NOT NULL REFERENCES dbo.Warehouses(id),
        created_by nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL REFERENCES dbo.Users(user_id),
        created_at datetime NOT NULL,
        note nvarchar(250) NULL,
        CONSTRAINT CK_WarehouseTransfers_DifferentWarehouses CHECK (source_warehouse_id <> destination_warehouse_id)
    );
END;

IF OBJECT_ID(N'dbo.WarehouseTransferLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseTransferLines (
        transfer_id uniqueidentifier NOT NULL REFERENCES dbo.WarehouseTransfers(transfer_id),
        source_lot_id int NOT NULL REFERENCES dbo.WarehouseIngredientLots(lot_id),
        destination_lot_id int NOT NULL REFERENCES dbo.WarehouseIngredientLots(lot_id),
        quantity decimal(12,3) NOT NULL,
        CONSTRAINT PK_WarehouseTransferLines PRIMARY KEY (transfer_id, source_lot_id),
        CONSTRAINT UQ_WarehouseTransferLines_DestinationLot UNIQUE (destination_lot_id),
        CONSTRAINT CK_WarehouseTransferLines_Quantity CHECK (quantity > 0)
    );
END;

COMMIT TRANSACTION;
GO


SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.WarehouseTransfers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseTransfers (
        transfer_id uniqueidentifier NOT NULL CONSTRAINT PK_WarehouseTransfers PRIMARY KEY,
        transfer_number int IDENTITY(1,1) NOT NULL CONSTRAINT UQ_WarehouseTransfers_Number UNIQUE,
        source_warehouse_id int NOT NULL REFERENCES dbo.Warehouses(id),
        destination_warehouse_id int NOT NULL REFERENCES dbo.Warehouses(id),
        created_by nchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL REFERENCES dbo.Users(user_id),
        created_at datetime NOT NULL,
        note nvarchar(250) NULL,
        CONSTRAINT CK_WarehouseTransfers_DifferentWarehouses CHECK (source_warehouse_id <> destination_warehouse_id)
    );
END;

IF OBJECT_ID(N'dbo.WarehouseTransferLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarehouseTransferLines (
        transfer_id uniqueidentifier NOT NULL REFERENCES dbo.WarehouseTransfers(transfer_id),
        source_lot_id int NOT NULL REFERENCES dbo.WarehouseIngredientLots(lot_id),
        destination_lot_id int NOT NULL REFERENCES dbo.WarehouseIngredientLots(lot_id),
        quantity decimal(12,3) NOT NULL,
        CONSTRAINT PK_WarehouseTransferLines PRIMARY KEY (transfer_id, source_lot_id),
        CONSTRAINT UQ_WarehouseTransferLines_DestinationLot UNIQUE (destination_lot_id),
        CONSTRAINT CK_WarehouseTransferLines_Quantity CHECK (quantity > 0)
    );
END;

COMMIT TRANSACTION;
GO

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

IF COL_LENGTH(N'dbo.Vouchers', N'is_birthday') IS NULL
    ALTER TABLE dbo.Vouchers ADD is_birthday bit NOT NULL
        CONSTRAINT DF_Vouchers_IsBirthday DEFAULT (0) WITH VALUES;
GO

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

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Recipe', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Recipe ADD issue_warehouse_id int NULL');

IF OBJECT_ID(N'dbo.FK_Recipe_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Recipe ADD CONSTRAINT FK_Recipe_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

COMMIT TRANSACTION;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Toppings', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.Toppings ADD issue_warehouse_id int NULL');

IF COL_LENGTH(N'dbo.OrderDetailToppings', N'issue_warehouse_id') IS NULL
    EXEC(N'ALTER TABLE dbo.OrderDetailToppings ADD issue_warehouse_id int NULL');

IF OBJECT_ID(N'dbo.FK_Toppings_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.Toppings ADD CONSTRAINT FK_Toppings_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

IF OBJECT_ID(N'dbo.FK_OrderDetailToppings_IssueWarehouse', N'F') IS NULL
    EXEC(N'ALTER TABLE dbo.OrderDetailToppings ADD CONSTRAINT FK_OrderDetailToppings_IssueWarehouse
        FOREIGN KEY (issue_warehouse_id) REFERENCES dbo.Warehouses(id)');

COMMIT TRANSACTION;
GO
