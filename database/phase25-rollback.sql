/* Destructive rollback for Phase 25. Export CRM notes and outbox first if they must be retained. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.MarketingMessageOutbox', N'U') IS NOT NULL DROP TABLE dbo.MarketingMessageOutbox;
IF OBJECT_ID(N'dbo.AbandonedCarts', N'U') IS NOT NULL DROP TABLE dbo.AbandonedCarts;
IF OBJECT_ID(N'dbo.CustomerCrmNotes', N'U') IS NOT NULL DROP TABLE dbo.CustomerCrmNotes;
COMMIT TRANSACTION;
