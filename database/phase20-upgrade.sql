/* Roshan Store - Phase 20 upgrade from Phase 19 (SQL Server 2022)
   Take a verified backup before execution. Run once against the existing database. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.VendorOrderGroups', 'ShippingAmount') IS NULL
    ALTER TABLE dbo.VendorOrderGroups ADD ShippingAmount decimal(18,2) NOT NULL CONSTRAINT DF_VendorOrderGroups_ShippingAmount DEFAULT (0);

IF OBJECT_ID('dbo.VendorShipments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VendorShipments (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorShipments PRIMARY KEY,
        VendorOrderGroupId int NOT NULL,
        Provider nvarchar(80) NOT NULL,
        TrackingNumber nvarchar(120) NOT NULL,
        Status nvarchar(24) NOT NULL,
        Note nvarchar(500) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        ShippedAtUtc datetime2 NULL,
        DeliveredAtUtc datetime2 NULL,
        CONSTRAINT FK_VendorShipments_VendorOrderGroups FOREIGN KEY (VendorOrderGroupId) REFERENCES dbo.VendorOrderGroups(Id)
    );
    CREATE UNIQUE INDEX IX_VendorShipments_VendorOrderGroupId ON dbo.VendorShipments(VendorOrderGroupId);
    CREATE UNIQUE INDEX IX_VendorShipments_TrackingNumber ON dbo.VendorShipments(TrackingNumber) WHERE TrackingNumber <> N'';
END;

IF OBJECT_ID('dbo.VendorKycProfiles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VendorKycProfiles (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorKycProfiles PRIMARY KEY,
        VendorId int NOT NULL,
        LegalName nvarchar(160) NOT NULL,
        NationalOrBusinessId nvarchar(80) NOT NULL,
        ContactPhone nvarchar(30) NOT NULL,
        Status nvarchar(24) NOT NULL,
        AdminNote nvarchar(500) NULL,
        UpdatedAtUtc datetime2 NOT NULL,
        ReviewedAtUtc datetime2 NULL,
        CONSTRAINT FK_VendorKycProfiles_Vendors FOREIGN KEY (VendorId) REFERENCES dbo.Vendors(Id)
    );
    CREATE UNIQUE INDEX IX_VendorKycProfiles_VendorId ON dbo.VendorKycProfiles(VendorId);
END;

IF OBJECT_ID('dbo.VendorReturnCases', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VendorReturnCases (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VendorReturnCases PRIMARY KEY,
        VendorOrderGroupId int NOT NULL,
        VendorId int NOT NULL,
        CustomerId int NOT NULL,
        Reason nvarchar(1000) NOT NULL,
        Status nvarchar(24) NOT NULL,
        ResolutionNote nvarchar(1000) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        ResolvedAtUtc datetime2 NULL,
        CONSTRAINT FK_VendorReturnCases_VendorOrderGroups FOREIGN KEY (VendorOrderGroupId) REFERENCES dbo.VendorOrderGroups(Id),
        CONSTRAINT FK_VendorReturnCases_Vendors FOREIGN KEY (VendorId) REFERENCES dbo.Vendors(Id),
        CONSTRAINT FK_VendorReturnCases_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
    );
    CREATE INDEX IX_VendorReturnCases_VendorId_Status_CreatedAtUtc ON dbo.VendorReturnCases(VendorId, Status, CreatedAtUtc);
    CREATE INDEX IX_VendorReturnCases_CustomerId_CreatedAtUtc ON dbo.VendorReturnCases(CustomerId, CreatedAtUtc);
END;

/* Initial shipping allocation is proportional to vendor gross amount.
   Rounding remainder stays unallocated and can be assigned by an administrator. */
;WITH GroupsByOrder AS (
    SELECT Id, OrderId, GrossAmount,
           SUM(GrossAmount) OVER (PARTITION BY OrderId) AS TotalGross
    FROM dbo.VendorOrderGroups
)
UPDATE g SET ShippingAmount = CASE WHEN x.TotalGross > 0
    THEN FLOOR((o.ShippingCost * x.GrossAmount / x.TotalGross) * 100) / 100 ELSE 0 END
FROM dbo.VendorOrderGroups g
JOIN GroupsByOrder x ON x.Id = g.Id
JOIN dbo.Orders o ON o.Id = g.OrderId
WHERE g.ShippingAmount = 0 AND o.ShippingCost > 0;

COMMIT TRANSACTION;
