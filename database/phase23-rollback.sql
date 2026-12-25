/* Destructive rollback: removes fiscal period records; journal entries remain intact. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.FiscalPeriods', N'U') IS NOT NULL DROP TABLE dbo.FiscalPeriods;
/* Account 1150 is retained because posted journal lines may reference it. */
COMMIT TRANSACTION;
GO
