/* Destructive rollback for Phase 22. Export journal data before running. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.JournalLines', N'U') IS NOT NULL DROP TABLE dbo.JournalLines;
IF OBJECT_ID(N'dbo.JournalEntries', N'U') IS NOT NULL DROP TABLE dbo.JournalEntries;
IF OBJECT_ID(N'dbo.ChartOfAccounts', N'U') IS NOT NULL DROP TABLE dbo.ChartOfAccounts;
COMMIT TRANSACTION;
GO
