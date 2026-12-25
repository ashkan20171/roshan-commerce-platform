/* Roshan Store Phase 19 rollback. BACK UP DATABASE first. This removes Phase 19 financial and warehouse data. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.VendorInventories',N'U') IS NOT NULL DROP TABLE dbo.VendorInventories;
IF OBJECT_ID(N'dbo.VendorWarehouses',N'U') IS NOT NULL DROP TABLE dbo.VendorWarehouses;
IF OBJECT_ID(N'dbo.VendorPayoutRequests',N'U') IS NOT NULL DROP TABLE dbo.VendorPayoutRequests;
IF OBJECT_ID(N'dbo.VendorLedgerEntries',N'U') IS NOT NULL DROP TABLE dbo.VendorLedgerEntries;
IF OBJECT_ID(N'dbo.VendorOrderGroups',N'U') IS NOT NULL DROP TABLE dbo.VendorOrderGroups;
IF COL_LENGTH(N'dbo.OrderItems',N'LineDiscountAmount') IS NOT NULL ALTER TABLE dbo.OrderItems DROP CONSTRAINT DF_OrderItems_LineDiscountAmount;
IF COL_LENGTH(N'dbo.OrderItems',N'LineDiscountAmount') IS NOT NULL ALTER TABLE dbo.OrderItems DROP COLUMN LineDiscountAmount;
COMMIT TRANSACTION;
