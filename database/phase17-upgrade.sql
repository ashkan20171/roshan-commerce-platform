/*
  Roshan Store Phase 17 additive SQL upgrade.
  Use ONLY when upgrading an existing Phase 16 database and the source tree
  does not contain its original EF Core Migrations folder/snapshot.
  Back up the database before applying. This script is idempotent.
*/
IF COL_LENGTH('dbo.AiUsageLogs', 'AgentName') IS NULL
BEGIN
    ALTER TABLE dbo.AiUsageLogs
      ADD AgentName nvarchar(40) NOT NULL
      CONSTRAINT DF_AiUsageLogs_AgentName DEFAULT ('support');
END;

IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedInputTokens') IS NULL
BEGIN
    ALTER TABLE dbo.AiUsageLogs
      ADD EstimatedInputTokens int NOT NULL
      CONSTRAINT DF_AiUsageLogs_EstimatedInputTokens DEFAULT (0);
END;

IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedOutputTokens') IS NULL
BEGIN
    ALTER TABLE dbo.AiUsageLogs
      ADD EstimatedOutputTokens int NOT NULL
      CONSTRAINT DF_AiUsageLogs_EstimatedOutputTokens DEFAULT (0);
END;

IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedCostUsd') IS NULL
BEGIN
    ALTER TABLE dbo.AiUsageLogs
      ADD EstimatedCostUsd decimal(18,8) NOT NULL
      CONSTRAINT DF_AiUsageLogs_EstimatedCostUsd DEFAULT (0);
END;
GO
