/* Roshan Store Phase 19 - SQL Server upgrade. BACK UP DATABASE before running. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.OrderItems', N'LineDiscountAmount') IS NULL
    ALTER TABLE dbo.OrderItems ADD LineDiscountAmount decimal(18,2) NOT NULL CONSTRAINT DF_OrderItems_LineDiscountAmount DEFAULT 0;

IF OBJECT_ID(N'dbo.VendorOrderGroups', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.VendorOrderGroups(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorOrderGroups PRIMARY KEY,
  OrderId int NOT NULL, VendorId int NOT NULL, Status nvarchar(24) NOT NULL CONSTRAINT DF_VendorOrderGroups_Status DEFAULT N'PendingPayment',
  GrossAmount decimal(18,2) NOT NULL, CommissionAmount decimal(18,2) NOT NULL, NetAmount decimal(18,2) NOT NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_VendorOrderGroups_Created DEFAULT SYSUTCDATETIME(), CreditedAtUtc datetime2 NULL,
  CONSTRAINT FK_VendorOrderGroups_Orders FOREIGN KEY(OrderId) REFERENCES dbo.Orders(Id),
  CONSTRAINT FK_VendorOrderGroups_Vendors FOREIGN KEY(VendorId) REFERENCES dbo.Vendors(Id));
 CREATE UNIQUE INDEX IX_VendorOrderGroups_OrderId_VendorId ON dbo.VendorOrderGroups(OrderId,VendorId);
END;

IF OBJECT_ID(N'dbo.VendorLedgerEntries', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.VendorLedgerEntries(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorLedgerEntries PRIMARY KEY,
  VendorId int NOT NULL, Type nvarchar(32) NOT NULL, Amount decimal(18,2) NOT NULL,
  ReferenceType nvarchar(32) NOT NULL, ReferenceKey nvarchar(100) NOT NULL, Description nvarchar(300) NOT NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_VendorLedgerEntries_Created DEFAULT SYSUTCDATETIME(),
  CONSTRAINT FK_VendorLedgerEntries_Vendors FOREIGN KEY(VendorId) REFERENCES dbo.Vendors(Id));
 CREATE UNIQUE INDEX IX_VendorLedgerEntries_Idempotency ON dbo.VendorLedgerEntries(VendorId,ReferenceType,ReferenceKey);
END;

IF OBJECT_ID(N'dbo.VendorPayoutRequests', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.VendorPayoutRequests(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorPayoutRequests PRIMARY KEY,
  VendorId int NOT NULL, Amount decimal(18,2) NOT NULL, Status nvarchar(24) NOT NULL CONSTRAINT DF_VendorPayoutRequests_Status DEFAULT N'Pending',
  AdminNote nvarchar(500) NULL, PaymentReference nvarchar(120) NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_VendorPayoutRequests_Created DEFAULT SYSUTCDATETIME(),
  ReviewedAtUtc datetime2 NULL, PaidAtUtc datetime2 NULL,
  CONSTRAINT FK_VendorPayoutRequests_Vendors FOREIGN KEY(VendorId) REFERENCES dbo.Vendors(Id));
 CREATE INDEX IX_VendorPayoutRequests_VendorId_Status ON dbo.VendorPayoutRequests(VendorId,Status);
 CREATE UNIQUE INDEX IX_VendorPayoutRequests_PaymentReference ON dbo.VendorPayoutRequests(PaymentReference) WHERE PaymentReference IS NOT NULL;
END;
IF OBJECT_ID(N'dbo.VendorPayoutRequests',N'U') IS NOT NULL AND NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_VendorPayoutRequests_PaymentReference' AND object_id=OBJECT_ID(N'dbo.VendorPayoutRequests'))
    CREATE UNIQUE INDEX IX_VendorPayoutRequests_PaymentReference ON dbo.VendorPayoutRequests(PaymentReference) WHERE PaymentReference IS NOT NULL;

IF OBJECT_ID(N'dbo.VendorWarehouses', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.VendorWarehouses(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorWarehouses PRIMARY KEY,
  VendorId int NOT NULL, Name nvarchar(100) NOT NULL, Address nvarchar(500) NOT NULL,
  IsActive bit NOT NULL CONSTRAINT DF_VendorWarehouses_IsActive DEFAULT 1,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_VendorWarehouses_Created DEFAULT SYSUTCDATETIME(),
  CONSTRAINT FK_VendorWarehouses_Vendors FOREIGN KEY(VendorId) REFERENCES dbo.Vendors(Id));
 CREATE UNIQUE INDEX IX_VendorWarehouses_VendorId_Name ON dbo.VendorWarehouses(VendorId,Name);
END;

IF OBJECT_ID(N'dbo.VendorInventories', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.VendorInventories(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorInventories PRIMARY KEY,
  VendorId int NOT NULL, WarehouseId int NOT NULL, ProductId int NOT NULL, Quantity int NOT NULL,
  UpdatedAtUtc datetime2 NOT NULL CONSTRAINT DF_VendorInventories_Updated DEFAULT SYSUTCDATETIME(),
  CONSTRAINT FK_VendorInventories_Vendors FOREIGN KEY(VendorId) REFERENCES dbo.Vendors(Id),
  CONSTRAINT FK_VendorInventories_Warehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.VendorWarehouses(Id),
  CONSTRAINT FK_VendorInventories_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id),
  CONSTRAINT CK_VendorInventories_Quantity CHECK(Quantity >= 0));
 CREATE UNIQUE INDEX IX_VendorInventories_WarehouseId_ProductId ON dbo.VendorInventories(WarehouseId,ProductId);
 CREATE INDEX IX_VendorInventories_VendorId_ProductId ON dbo.VendorInventories(VendorId,ProductId);
END;

/* Backfill vendor-level order groups from existing order lines. */
INSERT dbo.VendorOrderGroups(OrderId,VendorId,Status,GrossAmount,CommissionAmount,NetAmount,CreatedAtUtc,CreditedAtUtc)
SELECT oi.OrderId,oi.VendorId,o.Status,SUM(oi.UnitPrice*oi.Quantity-oi.LineDiscountAmount),SUM((oi.UnitPrice*oi.Quantity-oi.LineDiscountAmount)-oi.VendorNetAmount),SUM(oi.VendorNetAmount),MIN(o.CreatedAtUtc),
       CASE WHEN o.Status=N'Delivered' THEN o.DeliveredAtUtc ELSE NULL END
FROM dbo.OrderItems oi JOIN dbo.Orders o ON o.Id=oi.OrderId
WHERE oi.VendorId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.VendorOrderGroups g WHERE g.OrderId=oi.OrderId AND g.VendorId=oi.VendorId)
GROUP BY oi.OrderId,oi.VendorId,o.Status,o.DeliveredAtUtc;

/* Existing delivered orders become opening credits exactly once. */
INSERT dbo.VendorLedgerEntries(VendorId,Type,Amount,ReferenceType,ReferenceKey,Description,CreatedAtUtc)
SELECT g.VendorId,N'OrderCredit',g.NetAmount,N'VendorOrderGroup',CONVERT(nvarchar(100),g.Id),
       CONCAT(N'سهم فروشنده از سفارش تحویل‌شده شماره ',o.OrderNumber),COALESCE(g.CreditedAtUtc,o.DeliveredAtUtc,SYSUTCDATETIME())
FROM dbo.VendorOrderGroups g JOIN dbo.Orders o ON o.Id=g.OrderId
WHERE g.Status=N'Delivered' AND NOT EXISTS(SELECT 1 FROM dbo.VendorLedgerEntries l WHERE l.VendorId=g.VendorId AND l.ReferenceType=N'VendorOrderGroup' AND l.ReferenceKey=CONVERT(nvarchar(100),g.Id));

/* Create a default warehouse per vendor and seed its inventory from the current product stock. */
INSERT dbo.VendorWarehouses(VendorId,Name,Address)
SELECT v.Id,N'انبار اصلی',N'' FROM dbo.Vendors v
WHERE NOT EXISTS(SELECT 1 FROM dbo.VendorWarehouses w WHERE w.VendorId=v.Id);
INSERT dbo.VendorInventories(VendorId,WarehouseId,ProductId,Quantity)
SELECT p.VendorId,w.Id,p.Id,p.StockQuantity FROM dbo.Products p
JOIN dbo.VendorWarehouses w ON w.VendorId=p.VendorId AND w.Name=N'انبار اصلی'
WHERE p.VendorId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.VendorInventories i WHERE i.ProductId=p.Id AND i.WarehouseId=w.Id);

COMMIT TRANSACTION;
