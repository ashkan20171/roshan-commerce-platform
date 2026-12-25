/* Roshan Store - Phase 23: fiscal periods and operational journal posting */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.FiscalPeriods', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.FiscalPeriods (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_FiscalPeriods PRIMARY KEY,
  Name nvarchar(100) NOT NULL, StartsOn datetime2 NOT NULL, EndsOn datetime2 NOT NULL,
  Status nvarchar(16) NOT NULL CONSTRAINT DF_FiscalPeriods_Status DEFAULT('Open'),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_FiscalPeriods_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  ClosedAtUtc datetime2 NULL, ClosedBy nvarchar(254) NULL,
  CONSTRAINT CK_FiscalPeriods_Range CHECK(EndsOn >= StartsOn),
  CONSTRAINT CK_FiscalPeriods_Status CHECK(Status IN ('Open','Closed'))
 );
 CREATE UNIQUE INDEX IX_FiscalPeriods_StartsOn_EndsOn ON dbo.FiscalPeriods(StartsOn, EndsOn);
 CREATE INDEX IX_FiscalPeriods_Status_StartsOn_EndsOn ON dbo.FiscalPeriods(Status, StartsOn, EndsOn);
END;
/* Currency code TOMAN needs five characters; retain existing IRR values for explicit review. */
IF COL_LENGTH('dbo.PaymentAttempts','Currency') IS NOT NULL
    ALTER TABLE dbo.PaymentAttempts ALTER COLUMN Currency nvarchar(5) NOT NULL;
IF COL_LENGTH('dbo.RefundRequests','Currency') IS NOT NULL
    ALTER TABLE dbo.RefundRequests ALTER COLUMN Currency nvarchar(5) NOT NULL;
IF COL_LENGTH('dbo.FinancialReconciliationRecords','Currency') IS NOT NULL
    ALTER TABLE dbo.FinancialReconciliationRecords ALTER COLUMN Currency nvarchar(5) NOT NULL;
IF OBJECT_ID(N'dbo.DF_RefundRequests_Currency', N'D') IS NOT NULL
    ALTER TABLE dbo.RefundRequests DROP CONSTRAINT DF_RefundRequests_Currency;
IF OBJECT_ID(N'dbo.DF_FinancialRecon_Currency', N'D') IS NOT NULL
    ALTER TABLE dbo.FinancialReconciliationRecords DROP CONSTRAINT DF_FinancialRecon_Currency;
ALTER TABLE dbo.RefundRequests ADD CONSTRAINT DF_RefundRequests_Currency DEFAULT N'TOMAN' FOR Currency;
ALTER TABLE dbo.FinancialReconciliationRecords ADD CONSTRAINT DF_FinancialRecon_Currency DEFAULT N'TOMAN' FOR Currency;

IF NOT EXISTS (SELECT 1 FROM dbo.ChartOfAccounts WHERE Code='1150')
 INSERT dbo.ChartOfAccounts(Code,Name,AccountType,ParentAccountId,IsActive,CreatedAtUtc) VALUES('1150',N'مطالبات از درگاه پرداخت','Asset',NULL,1,SYSUTCDATETIME());
COMMIT TRANSACTION;
GO
