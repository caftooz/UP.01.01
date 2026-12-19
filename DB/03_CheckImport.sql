USE [ShoeShop];
GO
SELECT N'Roles' AS [TableName], COUNT(*) AS [ActualRows], 3 AS [ExpectedRows] FROM dbo.[Roles]
UNION ALL
SELECT N'People' AS [TableName], COUNT(*) AS [ActualRows], 8 AS [ExpectedRows] FROM dbo.[People]
UNION ALL
SELECT N'Users' AS [TableName], COUNT(*) AS [ActualRows], 10 AS [ExpectedRows] FROM dbo.[Users]
UNION ALL
SELECT N'Categories' AS [TableName], COUNT(*) AS [ActualRows], 2 AS [ExpectedRows] FROM dbo.[Categories]
UNION ALL
SELECT N'Manufacturers' AS [TableName], COUNT(*) AS [ActualRows], 6 AS [ExpectedRows] FROM dbo.[Manufacturers]
UNION ALL
SELECT N'Suppliers' AS [TableName], COUNT(*) AS [ActualRows], 2 AS [ExpectedRows] FROM dbo.[Suppliers]
UNION ALL
SELECT N'Units' AS [TableName], COUNT(*) AS [ActualRows], 1 AS [ExpectedRows] FROM dbo.[Units]
UNION ALL
SELECT N'Products' AS [TableName], COUNT(*) AS [ActualRows], 30 AS [ExpectedRows] FROM dbo.[Products]
UNION ALL
SELECT N'Stocks (known sizes)' AS [TableName], COUNT(*) AS [ActualRows], 50 AS [ExpectedRows] FROM dbo.[Stocks] WHERE Size IS NOT NULL
UNION ALL
SELECT N'Stocks (unspecified sizes)' AS [TableName], COUNT(*) AS [ActualRows], 12 AS [ExpectedRows] FROM dbo.[Stocks] WHERE Size IS NULL
UNION ALL
SELECT N'PickupPoints' AS [TableName], COUNT(*) AS [ActualRows], 36 AS [ExpectedRows] FROM dbo.[PickupPoints]
UNION ALL
SELECT N'Statuses' AS [TableName], COUNT(*) AS [ActualRows], 2 AS [ExpectedRows] FROM dbo.[Statuses]
UNION ALL
SELECT N'Orders' AS [TableName], COUNT(*) AS [ActualRows], 10 AS [ExpectedRows] FROM dbo.[Orders]
UNION ALL
SELECT N'OrderItems' AS [TableName], COUNT(*) AS [ActualRows], 20 AS [ExpectedRows] FROM dbo.[OrderItems];
