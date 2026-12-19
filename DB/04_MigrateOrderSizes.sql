-- Для существующей базы со старой связью OrderItems.ProductId.
-- Выполнить один раз в SSMS после резервного копирования базы.
USE ShoeShop;
GO
SET XACT_ABORT ON;
IF COL_LENGTH('dbo.OrderItems', 'StockId') IS NOT NULL
BEGIN
    PRINT N'Схема уже обновлена.';
    RETURN;
END;
IF COL_LENGTH('dbo.OrderItems', 'ProductId') IS NULL
    THROW 50010, N'Не найдена исходная схема OrderItems.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    ALTER TABLE dbo.Stocks DROP CONSTRAINT CK_Stocks_Quantity, UQ_Stocks_Size;
    ALTER TABLE dbo.Stocks ALTER COLUMN Size int NULL;
    ALTER TABLE dbo.Stocks ADD CONSTRAINT UQ_Stocks_Size UNIQUE(ProductId, Size);
    ALTER TABLE dbo.Stocks ADD CONSTRAINT CK_Stocks_Quantity CHECK
        (Quantity >= 0 AND ((Size IS NULL AND Quantity = 0) OR (Size IS NOT NULL AND Size > 0)));

    -- В старых заказах нет размера. NULL не означает реальный складской остаток.
    EXEC sp_executesql N'
    INSERT INTO dbo.Stocks (ProductId, Size, Quantity)
    SELECT DISTINCT i.ProductId, NULL, 0
    FROM dbo.OrderItems AS i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Stocks AS s WHERE s.ProductId = i.ProductId AND s.Size IS NULL);';

    ALTER TABLE dbo.OrderItems ADD StockId int NULL;
    EXEC sp_executesql N'
        UPDATE i SET StockId = s.Id
        FROM dbo.OrderItems i
        JOIN dbo.Stocks s ON s.ProductId = i.ProductId AND s.Size IS NULL;
        ALTER TABLE dbo.OrderItems ALTER COLUMN StockId int NOT NULL;
        ALTER TABLE dbo.OrderItems ADD CONSTRAINT FK_OrderItems_Stock
            FOREIGN KEY (StockId) REFERENCES dbo.Stocks(Id);
        ALTER TABLE dbo.OrderItems ADD CONSTRAINT UQ_OrderItems_Stock UNIQUE(OrderId, StockId);';

    DECLARE @fk sysname = (
        SELECT fk.name FROM sys.foreign_keys fk
        JOIN sys.foreign_key_columns c ON c.constraint_object_id = fk.object_id
        WHERE fk.parent_object_id = OBJECT_ID('dbo.OrderItems')
          AND c.parent_column_id = COLUMNPROPERTY(OBJECT_ID('dbo.OrderItems'), 'ProductId', 'ColumnId')
          AND fk.referenced_object_id = OBJECT_ID('dbo.Products')
    );
    IF @fk IS NULL
        THROW 50011, N'Не найден внешний ключ OrderItems.ProductId.', 1;
    DECLARE @drop nvarchar(max) = N'ALTER TABLE dbo.OrderItems DROP CONSTRAINT ' + QUOTENAME(@fk);
    EXEC sp_executesql @drop;
    ALTER TABLE dbo.OrderItems DROP CONSTRAINT UQ_OrderItems_Product;
    EXEC sp_executesql N'ALTER TABLE dbo.OrderItems DROP COLUMN ProductId;';
    COMMIT TRANSACTION;
    PRINT N'Связь с размером добавлена. Состав и количество старых заказов сохранены.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
