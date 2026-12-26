IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [AuditLogId] int NOT NULL IDENTITY,
        [Username] nvarchar(max) NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [EntityName] nvarchar(max) NOT NULL,
        [Details] nvarchar(max) NULL,
        [Timestamp] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([AuditLogId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Category] (
        [CategoryId] int NOT NULL IDENTITY,
        [CategoryName] nvarchar(100) NOT NULL,
        [Slug] nvarchar(120) NOT NULL,
        [Description] nvarchar(255) NULL,
        [ParentId] int NULL,
        [OrderIndex] int NOT NULL DEFAULT 0,
        [ImageUrl] nvarchar(255) NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Category] PRIMARY KEY ([CategoryId]),
        CONSTRAINT [FK_Category_Category_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [Category] ([CategoryId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [DiscountRule] (
        [DiscountRuleId] int NOT NULL IDENTITY,
        [DaysBeforeExpiry] int NOT NULL,
        [DiscountPercent] decimal(5,2) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [Description] nvarchar(255) NULL,
        CONSTRAINT [PK_DiscountRule] PRIMARY KEY ([DiscountRuleId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Promotions] (
        [PromotionId] int NOT NULL IDENTITY,
        [PromotionCode] nvarchar(50) NOT NULL,
        [PromotionName] nvarchar(200) NOT NULL,
        [Description] nvarchar(max) NULL,
        [DiscountType] nvarchar(50) NOT NULL,
        [DiscountValue] decimal(18,2) NOT NULL,
        [MinimumOrderAmount] decimal(18,2) NOT NULL,
        [MaximumDiscountAmount] decimal(18,2) NULL,
        [TriggerProductId] int NULL,
        [TargetProductId] int NULL,
        [TargetCategoryId] int NULL,
        [RequiredQuantity] int NULL,
        [GiftQuantity] int NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Promotions] PRIMARY KEY ([PromotionId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Shifts] (
        [ShiftId] int NOT NULL IDENTITY,
        [Code] nvarchar(max) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [BreakMinute] int NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Shifts] PRIMARY KEY ([ShiftId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [StockAudits] (
        [Id] uniqueidentifier NOT NULL,
        [AuditDate] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [Zone] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [ReconciledAt] datetime2 NULL,
        [ReconciledBy] nvarchar(max) NULL,
        CONSTRAINT [PK_StockAudits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Supplier] (
        [SupplierId] int NOT NULL IDENTITY,
        [SupplierCode] nvarchar(50) NOT NULL,
        [SupplierName] nvarchar(150) NOT NULL,
        [ContactPerson] nvarchar(100) NULL,
        [PhoneNumber] nvarchar(15) NULL,
        [Email] nvarchar(100) NULL,
        [Address] nvarchar(255) NULL,
        [TaxCode] nvarchar(50) NULL,
        [LogoUrl] nvarchar(255) NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Supplier] PRIMARY KEY ([SupplierId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [User] (
        [UserId] int NOT NULL IDENTITY,
        [Username] nvarchar(50) NOT NULL,
        [PasswordHash] nvarchar(255) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(100) NOT NULL,
        [PhoneNumber] nvarchar(15) NULL,
        [DateOfBirth] datetime2 NULL,
        [Role] tinyint NOT NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [BranchId] int NULL,
        [RefreshToken] nvarchar(500) NULL,
        [RefreshTokenExpiryTime] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [UpdatedAt] datetime2 NULL,
        [IsOnline] bit NOT NULL,
        [LastLoginAt] datetime2 NULL,
        [LastActiveAt] datetime2 NULL,
        [CurrentMachineName] nvarchar(max) NULL,
        [CurrentIpAddress] nvarchar(max) NULL,
        [ManagerPin] nvarchar(max) NULL,
        CONSTRAINT [PK_User] PRIMARY KEY ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [StockAuditDetails] (
        [Id] uniqueidentifier NOT NULL,
        [StockAuditId] uniqueidentifier NOT NULL,
        [Barcode] nvarchar(max) NOT NULL,
        [SystemQty] int NOT NULL,
        [ActualQty] int NOT NULL,
        [LossReason] nvarchar(max) NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_StockAuditDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockAuditDetails_StockAudits_StockAuditId] FOREIGN KEY ([StockAuditId]) REFERENCES [StockAudits] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ImportInvoices] (
        [ImportInvoiceId] int NOT NULL IDENTITY,
        [InvoiceCode] nvarchar(max) NOT NULL,
        [SupplierId] int NOT NULL,
        [ImportDate] datetime2 NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_ImportInvoices] PRIMARY KEY ([ImportInvoiceId]),
        CONSTRAINT [FK_ImportInvoices_Supplier_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Supplier] ([SupplierId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Product] (
        [ProductId] int NOT NULL IDENTITY,
        [ProductName] nvarchar(150) NOT NULL,
        [Barcode] nvarchar(50) NOT NULL,
        [CategoryId] int NOT NULL,
        [SupplierId] int NULL,
        [Price] decimal(18,2) NOT NULL,
        [CostPrice] decimal(18,2) NULL,
        [ImageUrl] nvarchar(255) NULL,
        [Unit] nvarchar(20) NOT NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [ManufacturingDate] datetime2 NULL,
        [ExpiryDate] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Product] PRIMARY KEY ([ProductId]),
        CONSTRAINT [FK_Product_Category_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Category] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Product_Supplier_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Supplier] ([SupplierId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Customer] (
        [CustomerId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [LoyaltyPoints] int NOT NULL DEFAULT 0,
        [MembershipTier] int NOT NULL DEFAULT 1,
        [Gender] tinyint NULL,
        [Address] nvarchar(255) NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Customer] PRIMARY KEY ([CustomerId]),
        CONSTRAINT [FK_Customer_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [User] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Employees] (
        [EmployeeId] int NOT NULL IDENTITY,
        [EmployeeCode] nvarchar(max) NOT NULL,
        [UserId] int NOT NULL,
        [DepartmentId] int NULL,
        [ShiftId] int NULL,
        [Salary] decimal(18,2) NOT NULL,
        [HireDate] datetime2 NOT NULL,
        [Department] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([EmployeeId]),
        CONSTRAINT [FK_Employees_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Shifts] ([ShiftId]),
        CONSTRAINT [FK_Employees_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [User] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ImportReceipt] (
        [ImportReceiptId] int NOT NULL IDENTITY,
        [ReceiptCode] nvarchar(20) NOT NULL,
        [SupplierId] int NOT NULL,
        [BranchId] int NOT NULL,
        [ImportedByUserId] int NOT NULL,
        [ImportDate] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [ConfirmedAt] datetime2 NULL,
        [ConfirmedByUserId] int NULL,
        [TotalAmount] decimal(18,2) NOT NULL DEFAULT 0.0,
        [Status] tinyint NOT NULL,
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_ImportReceipt] PRIMARY KEY ([ImportReceiptId]),
        CONSTRAINT [FK_ImportReceipt_Supplier_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Supplier] ([SupplierId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ImportReceipt_User_ConfirmedByUserId] FOREIGN KEY ([ConfirmedByUserId]) REFERENCES [User] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ImportReceipt_User_ImportedByUserId] FOREIGN KEY ([ImportedByUserId]) REFERENCES [User] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ShiftSessions] (
        [SessionId] int NOT NULL IDENTITY,
        [ShiftId] int NULL,
        [EmployeeId] int NOT NULL,
        [BranchId] int NOT NULL,
        [WorkstationName] nvarchar(max) NOT NULL,
        [IpAddress] nvarchar(max) NULL,
        [StartTime] datetime2 NOT NULL,
        [EndTime] datetime2 NULL,
        [InitialCash] decimal(18,2) NOT NULL,
        [TotalOrdersCount] int NOT NULL,
        [CashSalesAmount] decimal(18,2) NOT NULL,
        [QrSalesAmount] decimal(18,2) NOT NULL,
        [CardSalesAmount] decimal(18,2) NOT NULL,
        [TotalRevenue] decimal(18,2) NOT NULL,
        [ExpectedCash] decimal(18,2) NOT NULL,
        [ActualCash] decimal(18,2) NOT NULL,
        [DifferenceAmount] decimal(18,2) NOT NULL,
        [DiscrepancyReason] nvarchar(max) NULL,
        [Status] nvarchar(max) NOT NULL,
        [ManagerApprovedByUserId] int NULL,
        [ManagerNote] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_ShiftSessions] PRIMARY KEY ([SessionId]),
        CONSTRAINT [FK_ShiftSessions_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Shifts] ([ShiftId]),
        CONSTRAINT [FK_ShiftSessions_User_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [User] ([UserId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ShiftSessions_User_ManagerApprovedByUserId] FOREIGN KEY ([ManagerApprovedByUserId]) REFERENCES [User] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ImportInvoiceItems] (
        [ImportInvoiceItemId] int NOT NULL IDENTITY,
        [ImportInvoiceId] int NOT NULL,
        [ProductId] int NOT NULL,
        [Quantity] int NOT NULL,
        [CostPrice] decimal(18,2) NOT NULL,
        [ExpiryDate] datetime2 NOT NULL,
        CONSTRAINT [PK_ImportInvoiceItems] PRIMARY KEY ([ImportInvoiceItemId]),
        CONSTRAINT [FK_ImportInvoiceItems_ImportInvoices_ImportInvoiceId] FOREIGN KEY ([ImportInvoiceId]) REFERENCES [ImportInvoices] ([ImportInvoiceId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ImportInvoiceItems_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Inventory] (
        [InventoryId] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [BranchId] int NOT NULL,
        [QuantityOnHand] int NOT NULL DEFAULT 0,
        [MinStockLevel] int NOT NULL DEFAULT 10,
        [LastUpdated] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        CONSTRAINT [PK_Inventory] PRIMARY KEY ([InventoryId]),
        CONSTRAINT [FK_Inventory_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [InventoryBatches] (
        [BatchId] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [BatchCode] nvarchar(max) NOT NULL,
        [Quantity] int NOT NULL,
        [ManufacturingDate] datetime2 NOT NULL,
        [ExpiryDate] datetime2 NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [StorageLocation] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_InventoryBatches] PRIMARY KEY ([BatchId]),
        CONSTRAINT [FK_InventoryBatches_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ProductCategory] (
        [ProductId] int NOT NULL,
        [CategoryId] int NOT NULL,
        CONSTRAINT [PK_ProductCategory] PRIMARY KEY ([ProductId], [CategoryId]),
        CONSTRAINT [FK_ProductCategory_Category_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Category] ([CategoryId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductCategory_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ProductSupplier] (
        [ProductId] int NOT NULL,
        [SupplierId] int NOT NULL,
        [PurchasePrice] decimal(18,2) NOT NULL,
        [SupplierProductCode] nvarchar(50) NULL,
        [LeadTime] int NOT NULL DEFAULT 1,
        [MinimumOrderQuantity] int NOT NULL DEFAULT 1,
        [Rating] decimal(3,2) NOT NULL DEFAULT 5.0,
        [IsDefault] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_ProductSupplier] PRIMARY KEY ([ProductId], [SupplierId]),
        CONSTRAINT [FK_ProductSupplier_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductSupplier_Supplier_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Supplier] ([SupplierId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ProductUnitConversions] (
        [Id] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [UnitName] nvarchar(max) NOT NULL,
        [ConversionRate] int NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [Barcode] nvarchar(max) NULL,
        [IsDefault] bit NOT NULL,
        CONSTRAINT [PK_ProductUnitConversions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductUnitConversions_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [StockHistory] (
        [StockHistoryId] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [BranchId] int NOT NULL,
        [ChangeType] tinyint NOT NULL,
        [QuantityChange] int NOT NULL,
        [QuantityBefore] int NOT NULL,
        [QuantityAfter] int NOT NULL,
        [ExpiryDate] date NULL,
        [ReferenceId] int NULL,
        [Note] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [CreatedByUserId] int NOT NULL,
        CONSTRAINT [PK_StockHistory] PRIMARY KEY ([StockHistoryId]),
        CONSTRAINT [FK_StockHistory_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockHistory_User_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [User] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Attendances] (
        [AttendanceId] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [ShiftId] int NULL,
        [CheckIn] datetime2 NOT NULL,
        [CheckOut] datetime2 NULL,
        [LateMinute] int NOT NULL,
        [WorkingMinute] int NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Attendances] PRIMARY KEY ([AttendanceId]),
        CONSTRAINT [FK_Attendances_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([EmployeeId]) ON DELETE CASCADE,
        CONSTRAINT [FK_Attendances_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Shifts] ([ShiftId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [ImportDetail] (
        [ImportDetailId] int NOT NULL IDENTITY,
        [ImportReceiptId] int NOT NULL,
        [ProductId] int NOT NULL,
        [Quantity] int NOT NULL,
        [CostPrice] decimal(18,2) NOT NULL,
        [ExpiryDate] date NULL,
        [SubTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_ImportDetail] PRIMARY KEY ([ImportDetailId]),
        CONSTRAINT [FK_ImportDetail_ImportReceipt_ImportReceiptId] FOREIGN KEY ([ImportReceiptId]) REFERENCES [ImportReceipt] ([ImportReceiptId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ImportDetail_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Orders] (
        [OrderId] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [CustomerId] int NULL,
        [BranchId] int NOT NULL,
        [OrderDate] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [TotalAmount] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL DEFAULT 0.0,
        [VoucherId] int NULL,
        [FinalAmount] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [ShiftSessionId] int NULL,
        [CancelledAt] datetime2 NULL,
        [CancelledByUserId] int NULL,
        [ManagerApprovedByUserId] int NULL,
        [CancelReason] nvarchar(max) NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([OrderId]),
        CONSTRAINT [FK_Orders_Customer_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customer] ([CustomerId]) ON DELETE SET NULL,
        CONSTRAINT [FK_Orders_ShiftSessions_ShiftSessionId] FOREIGN KEY ([ShiftSessionId]) REFERENCES [ShiftSessions] ([SessionId]),
        CONSTRAINT [FK_Orders_User_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [User] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [OrderDetails] (
        [OrderDetailId] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [ProductId] int NOT NULL,
        [Quantity] int NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [SubTotal] decimal(18,2) NOT NULL,
        [ConversionRate] int NOT NULL,
        [UnitName] nvarchar(max) NULL,
        CONSTRAINT [PK_OrderDetails] PRIMARY KEY ([OrderDetailId]),
        CONSTRAINT [FK_OrderDetails_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderDetails_Product_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Product] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [OrderPromotions] (
        [OrderPromotionId] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [PromotionId] int NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_OrderPromotions] PRIMARY KEY ([OrderPromotionId]),
        CONSTRAINT [FK_OrderPromotions_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderPromotions_Promotions_PromotionId] FOREIGN KEY ([PromotionId]) REFERENCES [Promotions] ([PromotionId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Payments] (
        [PaymentId] int NOT NULL IDENTITY,
        [OrderId] int NOT NULL,
        [PaymentMethod] int NOT NULL,
        [AmountPaid] decimal(18,2) NOT NULL,
        [PaymentDate] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
        CONSTRAINT [FK_Payments_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [PaymentTransactions] (
        [PaymentTransactionId] int NOT NULL IDENTITY,
        [TransactionCode] nvarchar(100) NOT NULL,
        [OrderId] int NOT NULL,
        [PaymentMethod] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Gateway] nvarchar(50) NOT NULL,
        [GatewayTransactionId] nvarchar(150) NULL,
        [Status] nvarchar(30) NOT NULL,
        [PaymentUrl] nvarchar(500) NULL,
        [QrCode] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        [PaidAt] datetime2 NULL,
        [ExpiredAt] datetime2 NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY ([PaymentTransactionId]),
        CONSTRAINT [FK_PaymentTransactions_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [PointHistories] (
        [PointHistoryId] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [OrderId] int NULL,
        [PointChange] int NOT NULL,
        [Type] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        CONSTRAINT [PK_PointHistories] PRIMARY KEY ([PointHistoryId]),
        CONSTRAINT [FK_PointHistories_Customer_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customer] ([CustomerId]) ON DELETE CASCADE,
        CONSTRAINT [FK_PointHistories_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE TABLE [Vouchers] (
        [VoucherId] int NOT NULL IDENTITY,
        [CustomerId] int NULL,
        [Code] nvarchar(50) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL DEFAULT 0.0,
        [MinimumOrderAmount] decimal(18,2) NOT NULL DEFAULT 0.0,
        [ExpiryDate] datetime2 NOT NULL,
        [IsUsed] bit NOT NULL DEFAULT CAST(0 AS bit),
        [UsedAt] datetime2 NULL,
        [OrderId] int NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (CURRENT_TIMESTAMP),
        CONSTRAINT [PK_Vouchers] PRIMARY KEY ([VoucherId]),
        CONSTRAINT [FK_Vouchers_Customer_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customer] ([CustomerId]) ON DELETE SET NULL,
        CONSTRAINT [FK_Vouchers_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Attendances_EmployeeId] ON [Attendances] ([EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Attendances_ShiftId] ON [Attendances] ([ShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Category_CategoryName] ON [Category] ([CategoryName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Category_ParentId] ON [Category] ([ParentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Category_Slug] ON [Category] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Customer_UserId] ON [Customer] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Employees_ShiftId] ON [Employees] ([ShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Employees_UserId] ON [Employees] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportDetail_ImportReceiptId] ON [ImportDetail] ([ImportReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportDetail_ProductId] ON [ImportDetail] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportInvoiceItems_ImportInvoiceId] ON [ImportInvoiceItems] ([ImportInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportInvoiceItems_ProductId] ON [ImportInvoiceItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportInvoices_SupplierId] ON [ImportInvoices] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportReceipt_ConfirmedByUserId] ON [ImportReceipt] ([ConfirmedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportReceipt_ImportedByUserId] ON [ImportReceipt] ([ImportedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ImportReceipt_ReceiptCode] ON [ImportReceipt] ([ReceiptCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ImportReceipt_SupplierId] ON [ImportReceipt] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Inventory_ProductId_BranchId] ON [Inventory] ([ProductId], [BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_InventoryBatches_ProductId] ON [InventoryBatches] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_OrderDetails_OrderId] ON [OrderDetails] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_OrderDetails_ProductId] ON [OrderDetails] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_OrderPromotions_OrderId] ON [OrderPromotions] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_OrderPromotions_PromotionId] ON [OrderPromotions] ([PromotionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Orders_CustomerId] ON [Orders] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Orders_EmployeeId] ON [Orders] ([EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Orders_ShiftSessionId] ON [Orders] ([ShiftSessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Payments_OrderId] ON [Payments] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_OrderId] ON [PaymentTransactions] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentTransactions_TransactionCode] ON [PaymentTransactions] ([TransactionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_PointHistories_CustomerId] ON [PointHistories] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_PointHistories_OrderId] ON [PointHistories] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Product_Barcode] ON [Product] ([Barcode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Product_CategoryId] ON [Product] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Product_SupplierId] ON [Product] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ProductCategory_CategoryId] ON [ProductCategory] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ProductSupplier_ProductId_IsDefault] ON [ProductSupplier] ([ProductId], [IsDefault]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ProductSupplier_SupplierId] ON [ProductSupplier] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ProductUnitConversions_ProductId] ON [ProductUnitConversions] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ShiftSessions_EmployeeId] ON [ShiftSessions] ([EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ShiftSessions_ManagerApprovedByUserId] ON [ShiftSessions] ([ManagerApprovedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_ShiftSessions_ShiftId] ON [ShiftSessions] ([ShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_StockAuditDetails_StockAuditId] ON [StockAuditDetails] ([StockAuditId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_StockHistory_CreatedByUserId] ON [StockHistory] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_StockHistory_ProductId] ON [StockHistory] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Supplier_SupplierCode] ON [Supplier] ([SupplierCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Supplier_SupplierName] ON [Supplier] ([SupplierName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_User_Email] ON [User] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_User_Username] ON [User] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Vouchers_Code] ON [Vouchers] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Vouchers_CustomerId] ON [Vouchers] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    CREATE INDEX [IX_Vouchers_OrderId] ON [Vouchers] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226065411_SqlServerInitial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226065411_SqlServerInitial', N'10.0.12');
END;

COMMIT;
GO

