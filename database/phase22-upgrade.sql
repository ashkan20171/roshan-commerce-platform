/* Roshan Store - Phase 22: double-entry accounting
   Run against an existing Phase 21 database after taking a full backup. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.ChartOfAccounts', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.ChartOfAccounts (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChartOfAccounts PRIMARY KEY,
  Code nvarchar(20) NOT NULL, Name nvarchar(160) NOT NULL, AccountType nvarchar(20) NOT NULL,
  ParentAccountId int NULL, IsActive bit NOT NULL CONSTRAINT DF_ChartOfAccounts_IsActive DEFAULT(1),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ChartOfAccounts_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_ChartOfAccounts_Parent FOREIGN KEY(ParentAccountId) REFERENCES dbo.ChartOfAccounts(Id),
  CONSTRAINT CK_ChartOfAccounts_Type CHECK(AccountType IN ('Asset','Liability','Equity','Revenue','Expense'))
 );
 CREATE UNIQUE INDEX IX_ChartOfAccounts_Code ON dbo.ChartOfAccounts(Code);
END;
IF OBJECT_ID(N'dbo.JournalEntries', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.JournalEntries (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_JournalEntries PRIMARY KEY,
  EntryNumber nvarchar(32) NOT NULL, EntryDate datetime2 NOT NULL, Description nvarchar(500) NOT NULL,
  Status nvarchar(16) NOT NULL, SourceType nvarchar(40) NOT NULL, SourceReference nvarchar(120) NOT NULL,
  IdempotencyKey nvarchar(100) NOT NULL, CreatedBy nvarchar(254) NOT NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_JournalEntries_CreatedAtUtc DEFAULT(SYSUTCDATETIME()), PostedAtUtc datetime2 NULL,
  CONSTRAINT CK_JournalEntries_Status CHECK(Status IN ('Draft','Posted','Void'))
 );
 CREATE UNIQUE INDEX IX_JournalEntries_EntryNumber ON dbo.JournalEntries(EntryNumber);
 CREATE UNIQUE INDEX IX_JournalEntries_IdempotencyKey ON dbo.JournalEntries(IdempotencyKey);
 CREATE INDEX IX_JournalEntries_Status_EntryDate ON dbo.JournalEntries(Status, EntryDate);
END;
IF OBJECT_ID(N'dbo.JournalLines', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.JournalLines (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_JournalLines PRIMARY KEY,
  JournalEntryId bigint NOT NULL, AccountId int NOT NULL,
  Debit decimal(18,2) NOT NULL CONSTRAINT DF_JournalLines_Debit DEFAULT(0),
  Credit decimal(18,2) NOT NULL CONSTRAINT DF_JournalLines_Credit DEFAULT(0), Memo nvarchar(300) NULL,
  CONSTRAINT FK_JournalLines_JournalEntries FOREIGN KEY(JournalEntryId) REFERENCES dbo.JournalEntries(Id) ON DELETE CASCADE,
  CONSTRAINT FK_JournalLines_ChartOfAccounts FOREIGN KEY(AccountId) REFERENCES dbo.ChartOfAccounts(Id),
  CONSTRAINT CK_JournalLines_OneSide CHECK((Debit > 0 AND Credit = 0) OR (Credit > 0 AND Debit = 0))
 );
 CREATE INDEX IX_JournalLines_JournalEntryId ON dbo.JournalLines(JournalEntryId);
 CREATE INDEX IX_JournalLines_AccountId ON dbo.JournalLines(AccountId);
END;
COMMIT TRANSACTION;
GO
