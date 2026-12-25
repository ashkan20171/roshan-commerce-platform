/* Roshan Store Phase 25 - SQL Server 2022
   Upgrade from Phase 24. Back up the database before applying. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.CustomerCrmNotes', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CustomerCrmNotes (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerCrmNotes PRIMARY KEY,
  CustomerId int NOT NULL, Category nvarchar(32) NOT NULL, Body nvarchar(2000) NOT NULL,
  CreatedBy nvarchar(254) NOT NULL, CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_CustomerCrmNotes_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_CustomerCrmNotes_Customers FOREIGN KEY(CustomerId) REFERENCES dbo.Customers(Id)
 );
 CREATE INDEX IX_CustomerCrmNotes_CustomerId_CreatedAtUtc ON dbo.CustomerCrmNotes(CustomerId, CreatedAtUtc);
END;
IF OBJECT_ID(N'dbo.AbandonedCarts', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AbandonedCarts (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AbandonedCarts PRIMARY KEY,
  CustomerId int NOT NULL, ItemsJson nvarchar(12000) NOT NULL CONSTRAINT DF_AbandonedCarts_ItemsJson DEFAULT(N'[]'),
  ItemCount int NOT NULL CONSTRAINT DF_AbandonedCarts_ItemCount DEFAULT(0), EstimatedTotal decimal(18,2) NOT NULL CONSTRAINT DF_AbandonedCarts_EstimatedTotal DEFAULT(0),
  Currency nvarchar(5) NOT NULL CONSTRAINT DF_AbandonedCarts_Currency DEFAULT(N'TOMAN'), Status nvarchar(20) NOT NULL CONSTRAINT DF_AbandonedCarts_Status DEFAULT(N'Open'),
  LastActivityAtUtc datetime2 NOT NULL CONSTRAINT DF_AbandonedCarts_LastActivityAtUtc DEFAULT(SYSUTCDATETIME()),
  ReminderQueuedAtUtc datetime2 NULL, ConvertedAtUtc datetime2 NULL,
  CONSTRAINT FK_AbandonedCarts_Customers FOREIGN KEY(CustomerId) REFERENCES dbo.Customers(Id),
  CONSTRAINT CK_AbandonedCarts_Amounts CHECK(ItemCount >= 0 AND EstimatedTotal >= 0)
 );
 CREATE UNIQUE INDEX IX_AbandonedCarts_CustomerId ON dbo.AbandonedCarts(CustomerId);
 CREATE INDEX IX_AbandonedCarts_Status_LastActivityAtUtc ON dbo.AbandonedCarts(Status, LastActivityAtUtc);
END;
IF OBJECT_ID(N'dbo.MarketingMessageOutbox', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MarketingMessageOutbox (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MarketingMessageOutbox PRIMARY KEY,
  CustomerId int NOT NULL, Channel nvarchar(12) NOT NULL CONSTRAINT DF_MarketingMessageOutbox_Channel DEFAULT(N'Email'),
  Template nvarchar(40) NOT NULL, Destination nvarchar(254) NOT NULL, PayloadJson nvarchar(4000) NOT NULL,
  IdempotencyKey nvarchar(120) NOT NULL, Status nvarchar(24) NOT NULL CONSTRAINT DF_MarketingMessageOutbox_Status DEFAULT(N'PendingProvider'),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_MarketingMessageOutbox_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_MarketingMessageOutbox_Customers FOREIGN KEY(CustomerId) REFERENCES dbo.Customers(Id)
 );
 CREATE UNIQUE INDEX IX_MarketingMessageOutbox_IdempotencyKey ON dbo.MarketingMessageOutbox(IdempotencyKey);
 CREATE INDEX IX_MarketingMessageOutbox_Status_CreatedAtUtc ON dbo.MarketingMessageOutbox(Status, CreatedAtUtc);
END;
COMMIT TRANSACTION;
