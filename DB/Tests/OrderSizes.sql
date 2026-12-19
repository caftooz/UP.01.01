-- Only for an empty, isolated LocalDB instance in CI.
:On Error exit
IF DB_ID(N'ShoeShop') IS NOT NULL
    THROW 51000, 'This test requires an empty instance.', 1;
GO
:r DB/01_Create.sql
GO
-- The current schema already supports StockId. Reapplying the migration must be safe.
:r DB/04_MigrateOrderSizes.sql
GO
IF COL_LENGTH('dbo.OrderItems','StockId') IS NULL
    THROW 51001, 'Fresh schema is missing StockId.', 1;
GO

-- Minimal fixture matching the previous Products, Stocks and OrderItems relationships.
CREATE DATABASE ShoeShopLegacyTest;
GO
USE ShoeShopLegacyTest;
GO
CREATE TABLE dbo.Products (Id int PRIMARY KEY, Article nvarchar(40) NOT NULL);
CREATE TABLE dbo.Stocks (
    Id int IDENTITY PRIMARY KEY,
    ProductId int NOT NULL REFERENCES dbo.Products(Id),
    Size int NOT NULL,
    Quantity int NOT NULL,
    CONSTRAINT UQ_Stocks_Size UNIQUE (ProductId, Size),
    CONSTRAINT CK_Stocks_Quantity CHECK (Quantity >= 0 AND Size > 0)
);
CREATE TABLE dbo.Orders (Id int PRIMARY KEY);
CREATE TABLE dbo.OrderItems (
    Id int IDENTITY PRIMARY KEY,
    OrderId int NOT NULL REFERENCES dbo.Orders(Id),
    ProductId int NOT NULL REFERENCES dbo.Products(Id),
    Quantity int NOT NULL CHECK (Quantity > 0),
    CONSTRAINT UQ_OrderItems_Product UNIQUE (OrderId, ProductId)
);
INSERT dbo.Products VALUES (1, N'TEST-1');
INSERT dbo.Stocks (ProductId, Size, Quantity) VALUES (1, 39, 3), (1, 40, 4);
INSERT dbo.Orders VALUES (1), (2), (3);
INSERT dbo.OrderItems (OrderId, ProductId, Quantity) VALUES (1, 1, 2), (2, 1, 1);
GO
:r migration-test.sql
:r migration-test.sql
GO
IF DB_NAME() <> 'ShoeShopLegacyTest' OR COL_LENGTH('dbo.OrderItems','ProductId') IS NOT NULL
    THROW 51002, 'Legacy schema was not migrated.', 1;
IF (SELECT COUNT(*) FROM dbo.OrderItems) <> 2 OR
   (SELECT COUNT(*) FROM dbo.OrderItems i JOIN dbo.Stocks s ON i.StockId = s.Id
    WHERE s.Size IS NULL AND s.Quantity = 0 AND s.ProductId = 1 AND
        ((i.OrderId = 1 AND i.Quantity = 2) OR (i.OrderId = 2 AND i.Quantity = 1))) <> 2
    THROW 51003, 'Legacy order contents changed.', 1;
IF (SELECT SUM(Quantity) FROM dbo.Stocks) <> 7 OR (SELECT COUNT(*) FROM dbo.Stocks) <> 3
    THROW 51004, 'Stock totals or variants changed.', 1;

INSERT dbo.OrderItems (OrderId, StockId, Quantity)
SELECT 3, Id, 1 FROM dbo.Stocks WHERE ProductId = 1 AND Size IN (39, 40);
IF (SELECT COUNT(*) FROM dbo.OrderItems WHERE OrderId = 3) <> 2
    THROW 51005, 'Could not order two sizes of one article.', 1;
BEGIN TRY
    INSERT dbo.OrderItems (OrderId, StockId, Quantity)
    SELECT 3, Id, 1 FROM dbo.Stocks WHERE Size = 39;
    THROW 51006, 'Duplicate size accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
END CATCH;
BEGIN TRY
    DELETE dbo.Stocks WHERE Size = 40;
    THROW 51007, 'Deleted a size already in an order.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
PRINT 'Order size migration checks passed.';
GO
