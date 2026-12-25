/* Destructive rollback for Phase 17 usage columns. Back up first. */
IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedCostUsd') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP CONSTRAINT DF_AiUsageLogs_EstimatedCostUsd;
IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedCostUsd') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP COLUMN EstimatedCostUsd;
IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedOutputTokens') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP CONSTRAINT DF_AiUsageLogs_EstimatedOutputTokens;
IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedOutputTokens') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP COLUMN EstimatedOutputTokens;
IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedInputTokens') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP CONSTRAINT DF_AiUsageLogs_EstimatedInputTokens;
IF COL_LENGTH('dbo.AiUsageLogs', 'EstimatedInputTokens') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP COLUMN EstimatedInputTokens;
IF COL_LENGTH('dbo.AiUsageLogs', 'AgentName') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP CONSTRAINT DF_AiUsageLogs_AgentName;
IF COL_LENGTH('dbo.AiUsageLogs', 'AgentName') IS NOT NULL ALTER TABLE dbo.AiUsageLogs DROP COLUMN AgentName;
GO
