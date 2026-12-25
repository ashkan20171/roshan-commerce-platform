/* Roshan Store Phase 18 rollback. Back up first; this removes marketplace ownership data. */
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderItems_Vendors_VendorId') ALTER TABLE dbo.OrderItems DROP CONSTRAINT FK_OrderItems_Vendors_VendorId;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderItems_VendorId_OrderId' AND object_id = OBJECT_ID(N'dbo.OrderItems')) DROP INDEX IX_OrderItems_VendorId_OrderId ON dbo.OrderItems;
IF COL_LENGTH(N'dbo.OrderItems', N'VendorNetAmount') IS NOT NULL ALTER TABLE dbo.OrderItems DROP COLUMN VendorNetAmount;
IF COL_LENGTH(N'dbo.OrderItems', N'CommissionRateSnapshot') IS NOT NULL ALTER TABLE dbo.OrderItems DROP COLUMN CommissionRateSnapshot;
IF COL_LENGTH(N'dbo.OrderItems', N'VendorId') IS NOT NULL ALTER TABLE dbo.OrderItems DROP COLUMN VendorId;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_VendorId_VendorApprovalStatus' AND object_id = OBJECT_ID(N'dbo.Products')) DROP INDEX IX_Products_VendorId_VendorApprovalStatus ON dbo.Products;
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Vendors_VendorId') ALTER TABLE dbo.Products DROP CONSTRAINT FK_Products_Vendors_VendorId;
IF COL_LENGTH(N'dbo.Products', N'VendorApprovalStatus') IS NOT NULL ALTER TABLE dbo.Products DROP COLUMN VendorApprovalStatus;
IF COL_LENGTH(N'dbo.Products', N'VendorId') IS NOT NULL ALTER TABLE dbo.Products DROP COLUMN VendorId;
IF OBJECT_ID(N'dbo.Vendors', N'U') IS NOT NULL DROP TABLE dbo.Vendors;
