/* Destructive Phase 24 rollback. Export operational records before execution. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH(N'dbo.OrderItems', N'CostOfGoodsSnapshot') IS NOT NULL
 ALTER TABLE dbo.OrderItems DROP CONSTRAINT DF_OrderItems_CostOfGoodsSnapshot;
IF COL_LENGTH(N'dbo.OrderItems', N'CostOfGoodsSnapshot') IS NOT NULL
 ALTER TABLE dbo.OrderItems DROP COLUMN CostOfGoodsSnapshot;
DROP TABLE IF EXISTS dbo.InventoryTransactions;
DROP TABLE IF EXISTS dbo.InventoryLots;
DROP TABLE IF EXISTS dbo.WarehouseStocks;
DROP TABLE IF EXISTS dbo.PurchaseOrderLines;
DROP TABLE IF EXISTS dbo.PurchaseOrders;
DROP TABLE IF EXISTS dbo.Suppliers;
DROP TABLE IF EXISTS dbo.StoreWarehouses;
COMMIT TRANSACTION;
