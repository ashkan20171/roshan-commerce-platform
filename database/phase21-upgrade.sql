/* Roshan Store Phase 21 - SQL Server upgrade from Phase 20. Back up first. */
IF OBJECT_ID(N'dbo.RefundRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefundRequests (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RefundRequests PRIMARY KEY,
        OrderId INT NOT NULL, CustomerId INT NOT NULL, PaymentAttemptId INT NULL,
        Amount DECIMAL(18,2) NOT NULL, Currency NVARCHAR(3) NOT NULL CONSTRAINT DF_RefundRequests_Currency DEFAULT N'IRR',
        Reason NVARCHAR(1000) NOT NULL, Status NVARCHAR(24) NOT NULL CONSTRAINT DF_RefundRequests_Status DEFAULT N'Requested',
        AdminNote NVARCHAR(1000) NULL, ProviderRefundReference NVARCHAR(160) NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_RefundRequests_CreatedAt DEFAULT SYSUTCDATETIME(),
        ReviewedAtUtc DATETIME2 NULL, RefundedAtUtc DATETIME2 NULL,
        CONSTRAINT FK_RefundRequests_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id),
        CONSTRAINT FK_RefundRequests_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
        CONSTRAINT FK_RefundRequests_PaymentAttempts FOREIGN KEY (PaymentAttemptId) REFERENCES dbo.PaymentAttempts(Id)
    );
    CREATE INDEX IX_RefundRequests_CustomerId_CreatedAtUtc ON dbo.RefundRequests(CustomerId, CreatedAtUtc);
    CREATE INDEX IX_RefundRequests_OrderId_Status ON dbo.RefundRequests(OrderId, Status);
    CREATE UNIQUE INDEX IX_RefundRequests_ProviderRefundReference ON dbo.RefundRequests(ProviderRefundReference) WHERE ProviderRefundReference IS NOT NULL;
END;
GO
IF OBJECT_ID(N'dbo.FinancialReconciliationRecords', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FinancialReconciliationRecords (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FinancialReconciliationRecords PRIMARY KEY,
        Provider NVARCHAR(80) NOT NULL, StatementReference NVARCHAR(120) NOT NULL,
        TransactionReference NVARCHAR(160) NOT NULL, Direction NVARCHAR(12) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL, Currency NVARCHAR(3) NOT NULL CONSTRAINT DF_FinancialRecon_Currency DEFAULT N'IRR',
        Status NVARCHAR(24) NOT NULL CONSTRAINT DF_FinancialRecon_Status DEFAULT N'Unmatched',
        PaymentAttemptId INT NULL, Note NVARCHAR(500) NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_FinancialRecon_CreatedAt DEFAULT SYSUTCDATETIME(),
        MatchedAtUtc DATETIME2 NULL,
        CONSTRAINT FK_FinancialRecon_PaymentAttempts FOREIGN KEY (PaymentAttemptId) REFERENCES dbo.PaymentAttempts(Id)
    );
    CREATE UNIQUE INDEX IX_FinancialRecon_Provider_Statement_Transaction ON dbo.FinancialReconciliationRecords(Provider, StatementReference, TransactionReference);
    CREATE INDEX IX_FinancialRecon_Status_CreatedAtUtc ON dbo.FinancialReconciliationRecords(Status, CreatedAtUtc);
END;
GO
