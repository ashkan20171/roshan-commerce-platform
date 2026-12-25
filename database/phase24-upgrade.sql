/* Roshan Store Phase 24 - SQL Server 2022
   Back up the database before applying. Designed for a Phase 23 database. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH(N'dbo.OrderItems', N'CostOfGoodsSnapshot') IS NULL
 ALTER TABLE dbo.OrderItems ADD CostOfGoodsSnapshot decimal(18,2) NOT NULL CONSTRAINT DF_OrderItems_CostOfGoodsSnapshot DEFAULT(0);

IF OBJECT_ID(N'dbo.StoreWarehouses', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.StoreWarehouses (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_StoreWarehouses PRIMARY KEY,
  Code nvarchar(24) NOT NULL, Name nvarchar(120) NOT NULL, Address nvarchar(500) NOT NULL,
  IsActive bit NOT NULL CONSTRAINT DF_StoreWarehouses_IsActive DEFAULT(1),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_StoreWarehouses_CreatedAtUtc DEFAULT(SYSUTCDATETIME())
 );
 CREATE UNIQUE INDEX IX_StoreWarehouses_Code ON dbo.StoreWarehouses(Code);
END;
IF OBJECT_ID(N'dbo.Suppliers', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.Suppliers (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY,
  Name nvarchar(180) NOT NULL, EconomicCode nvarchar(32) NULL, Phone nvarchar(30) NULL, Email nvarchar(254) NULL,
  Address nvarchar(500) NOT NULL, IsActive bit NOT NULL CONSTRAINT DF_Suppliers_IsActive DEFAULT(1),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Suppliers_CreatedAtUtc DEFAULT(SYSUTCDATETIME())
 );
 CREATE INDEX IX_Suppliers_Name ON dbo.Suppliers(Name);
END;
IF OBJECT_ID(N'dbo.PurchaseOrders', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.PurchaseOrders (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PurchaseOrders PRIMARY KEY,
  Number nvarchar(40) NOT NULL, SupplierId int NOT NULL, WarehouseId int NOT NULL, Status nvarchar(20) NOT NULL,
  Currency nvarchar(5) NOT NULL CONSTRAINT DF_PurchaseOrders_Currency DEFAULT(N'TOMAN'),
  Subtotal decimal(18,2) NOT NULL, ReceivedTotal decimal(18,2) NOT NULL CONSTRAINT DF_PurchaseOrders_ReceivedTotal DEFAULT(0),
  Note nvarchar(1000) NULL, CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PurchaseOrders_CreatedAtUtc DEFAULT(SYSUTCDATETIME()), ReceivedAtUtc datetime2 NULL,
  CONSTRAINT FK_PurchaseOrders_Suppliers FOREIGN KEY(SupplierId) REFERENCES dbo.Suppliers(Id),
  CONSTRAINT FK_PurchaseOrders_StoreWarehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.StoreWarehouses(Id),
  CONSTRAINT CK_PurchaseOrders_Amounts CHECK(Subtotal >= 0 AND ReceivedTotal >= 0 AND ReceivedTotal <= Subtotal)
 );
 CREATE UNIQUE INDEX IX_PurchaseOrders_Number ON dbo.PurchaseOrders(Number);
 CREATE INDEX IX_PurchaseOrders_Status_CreatedAtUtc ON dbo.PurchaseOrders(Status, CreatedAtUtc);
END;
IF OBJECT_ID(N'dbo.PurchaseOrderLines', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.PurchaseOrderLines (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PurchaseOrderLines PRIMARY KEY,
  PurchaseOrderId bigint NOT NULL, ProductId int NOT NULL, Quantity int NOT NULL, ReceivedQuantity int NOT NULL CONSTRAINT DF_PurchaseOrderLines_ReceivedQuantity DEFAULT(0),
  UnitCost decimal(18,2) NOT NULL, LineTotal decimal(18,2) NOT NULL,
  CONSTRAINT FK_PurchaseOrderLines_PurchaseOrders FOREIGN KEY(PurchaseOrderId) REFERENCES dbo.PurchaseOrders(Id) ON DELETE CASCADE,
  CONSTRAINT FK_PurchaseOrderLines_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id),
  CONSTRAINT CK_PurchaseOrderLines_Quantities CHECK(Quantity > 0 AND ReceivedQuantity >= 0 AND ReceivedQuantity <= Quantity),
  CONSTRAINT CK_PurchaseOrderLines_Cost CHECK(UnitCost > 0 AND LineTotal >= 0)
 );
 CREATE INDEX IX_PurchaseOrderLines_PurchaseOrderId ON dbo.PurchaseOrderLines(PurchaseOrderId);
 CREATE INDEX IX_PurchaseOrderLines_ProductId ON dbo.PurchaseOrderLines(ProductId);
END;
IF OBJECT_ID(N'dbo.WarehouseStocks', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.WarehouseStocks (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_WarehouseStocks PRIMARY KEY,
  WarehouseId int NOT NULL, ProductId int NOT NULL, Quantity int NOT NULL, UpdatedAtUtc datetime2 NOT NULL,
  CONSTRAINT FK_WarehouseStocks_StoreWarehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.StoreWarehouses(Id),
  CONSTRAINT FK_WarehouseStocks_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id),
  CONSTRAINT CK_WarehouseStocks_Quantity CHECK(Quantity >= 0)
 );
 CREATE UNIQUE INDEX IX_WarehouseStocks_WarehouseId_ProductId ON dbo.WarehouseStocks(WarehouseId, ProductId);
END;
IF OBJECT_ID(N'dbo.InventoryLots', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.InventoryLots (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryLots PRIMARY KEY,
  WarehouseId int NOT NULL, ProductId int NOT NULL, PurchaseOrderLineId bigint NULL,
  OriginalQuantity int NOT NULL, RemainingQuantity int NOT NULL, UnitCost decimal(18,2) NOT NULL,
  ReceivedAtUtc datetime2 NOT NULL,
  CONSTRAINT FK_InventoryLots_StoreWarehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.StoreWarehouses(Id),
  CONSTRAINT FK_InventoryLots_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id),
  CONSTRAINT FK_InventoryLots_PurchaseOrderLines FOREIGN KEY(PurchaseOrderLineId) REFERENCES dbo.PurchaseOrderLines(Id),
  CONSTRAINT CK_InventoryLots_Quantities CHECK(OriginalQuantity > 0 AND RemainingQuantity >= 0 AND RemainingQuantity <= OriginalQuantity),
  CONSTRAINT CK_InventoryLots_UnitCost CHECK(UnitCost >= 0)
 );
 CREATE INDEX IX_InventoryLots_Warehouse_Product_Received ON dbo.InventoryLots(WarehouseId, ProductId, ReceivedAtUtc);
END;
IF OBJECT_ID(N'dbo.InventoryTransactions', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.InventoryTransactions (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryTransactions PRIMARY KEY,
  WarehouseId int NOT NULL, ProductId int NOT NULL, Type nvarchar(24) NOT NULL, QuantityDelta int NOT NULL, BalanceAfter int NOT NULL,
  UnitCost decimal(18,2) NOT NULL, ReferenceType nvarchar(32) NOT NULL, ReferenceKey nvarchar(100) NOT NULL,
  IdempotencyKey nvarchar(120) NOT NULL, CreatedAtUtc datetime2 NOT NULL,
  CONSTRAINT FK_InventoryTransactions_StoreWarehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.StoreWarehouses(Id),
  CONSTRAINT FK_InventoryTransactions_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id),
  CONSTRAINT CK_InventoryTransactions_Balance CHECK(BalanceAfter >= 0)
 );
 CREATE UNIQUE INDEX IX_InventoryTransactions_IdempotencyKey ON dbo.InventoryTransactions(IdempotencyKey);
 CREATE INDEX IX_InventoryTransactions_Warehouse_Product_Created ON dbo.InventoryTransactions(WarehouseId, ProductId, CreatedAtUtc);
END;
COMMIT TRANSACTION;
