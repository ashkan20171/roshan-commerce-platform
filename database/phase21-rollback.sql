/* DESTRUCTIVE: removes Phase 21 financial refund and reconciliation data. */
IF OBJECT_ID(N'dbo.FinancialReconciliationRecords', N'U') IS NOT NULL DROP TABLE dbo.FinancialReconciliationRecords;
IF OBJECT_ID(N'dbo.RefundRequests', N'U') IS NOT NULL DROP TABLE dbo.RefundRequests;
GO
