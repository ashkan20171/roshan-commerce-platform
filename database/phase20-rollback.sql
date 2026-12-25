/* Destructive rollback of Phase 20 schema. Backup first. Data in these tables will be lost. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.VendorReturnCases', 'U') IS NOT NULL DROP TABLE dbo.VendorReturnCases;
IF OBJECT_ID('dbo.VendorKycProfiles', 'U') IS NOT NULL DROP TABLE dbo.VendorKycProfiles;
IF OBJECT_ID('dbo.VendorShipments', 'U') IS NOT NULL DROP TABLE dbo.VendorShipments;
IF COL_LENGTH('dbo.VendorOrderGroups', 'ShippingAmount') IS NOT NULL
BEGIN
    ALTER TABLE dbo.VendorOrderGroups DROP CONSTRAINT DF_VendorOrderGroups_ShippingAmount;
    ALTER TABLE dbo.VendorOrderGroups DROP COLUMN ShippingAmount;
END;
COMMIT TRANSACTION;
