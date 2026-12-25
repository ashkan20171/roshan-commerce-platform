/* Roshan Store Phase 18 - SQL Server upgrade. Back up the database before execution. */
IF OBJECT_ID(N'dbo.Vendors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vendors (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vendors PRIMARY KEY,
        CustomerId int NOT NULL,
        StoreName nvarchar(120) NOT NULL,
        Slug nvarchar(140) NOT NULL,
        Description nvarchar(1500) NOT NULL,
        Status nvarchar(20) NOT NULL CONSTRAINT DF_Vendors_Status DEFAULT N'Pending',
        CommissionRate decimal(5,2) NOT NULL CONSTRAINT DF_Vendors_Commission DEFAULT 10,
        AdminNote nvarchar(500) NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Vendors_Created DEFAULT SYSUTCDATETIME(),
        ApprovedAtUtc datetime2 NULL,
        CONSTRAINT FK_Vendors_Customers_CustomerId FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
    );
    CREATE UNIQUE INDEX IX_Vendors_CustomerId ON dbo.Vendors(CustomerId);
    CREATE UNIQUE INDEX IX_Vendors_Slug ON dbo.Vendors(Slug);
END;
IF COL_LENGTH(N'dbo.Products', N'VendorId') IS NULL
    ALTER TABLE dbo.Products ADD VendorId int NULL;
IF COL_LENGTH(N'dbo.Products', N'VendorApprovalStatus') IS NULL
    ALTER TABLE dbo.Products ADD VendorApprovalStatus nvarchar(20) NOT NULL CONSTRAINT DF_Products_VendorApprovalStatus DEFAULT N'Approved';
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Vendors_VendorId')
    ALTER TABLE dbo.Products ADD CONSTRAINT FK_Products_Vendors_VendorId FOREIGN KEY (VendorId) REFERENCES dbo.Vendors(Id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_VendorId_VendorApprovalStatus' AND object_id = OBJECT_ID(N'dbo.Products'))
    CREATE INDEX IX_Products_VendorId_VendorApprovalStatus ON dbo.Products(VendorId, VendorApprovalStatus);
IF COL_LENGTH(N'dbo.OrderItems', N'VendorId') IS NULL
    ALTER TABLE dbo.OrderItems ADD VendorId int NULL;
IF COL_LENGTH(N'dbo.OrderItems', N'CommissionRateSnapshot') IS NULL
    ALTER TABLE dbo.OrderItems ADD CommissionRateSnapshot decimal(5,2) NOT NULL CONSTRAINT DF_OrderItems_CommissionRateSnapshot DEFAULT 0;
IF COL_LENGTH(N'dbo.OrderItems', N'VendorNetAmount') IS NULL
    ALTER TABLE dbo.OrderItems ADD VendorNetAmount decimal(18,2) NOT NULL CONSTRAINT DF_OrderItems_VendorNetAmount DEFAULT 0;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderItems_Vendors_VendorId')
    ALTER TABLE dbo.OrderItems ADD CONSTRAINT FK_OrderItems_Vendors_VendorId FOREIGN KEY (VendorId) REFERENCES dbo.Vendors(Id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderItems_VendorId_OrderId' AND object_id = OBJECT_ID(N'dbo.OrderItems'))
    CREATE INDEX IX_OrderItems_VendorId_OrderId ON dbo.OrderItems(VendorId, OrderId);
