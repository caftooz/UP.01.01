IF DB_ID(N'ShoeShop') IS NULL CREATE DATABASE ShoeShop;
GO
USE ShoeShop;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE TABLE dbo.Roles (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Name] nvarchar(80) NOT NULL
);
CREATE TABLE dbo.People (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [FullName] nvarchar(200) NOT NULL
);
CREATE TABLE dbo.Users (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [RoleId] int NOT NULL REFERENCES dbo.Roles(Id),
    [PersonId] int NOT NULL REFERENCES dbo.People(Id),
    [Login] nvarchar(200) NOT NULL,
    [Password] nvarchar(200) NOT NULL
);
CREATE TABLE dbo.Categories (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Name] nvarchar(100) NOT NULL
);
CREATE TABLE dbo.Manufacturers (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Name] nvarchar(100) NOT NULL
);
CREATE TABLE dbo.Suppliers (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Name] nvarchar(100) NOT NULL
);
CREATE TABLE dbo.Units (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Name] nvarchar(30) NOT NULL
);
CREATE TABLE dbo.Products (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Article] nvarchar(40) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [CategoryId] int NOT NULL REFERENCES dbo.Categories(Id),
    [ManufacturerId] int NOT NULL REFERENCES dbo.Manufacturers(Id),
    [SupplierId] int NOT NULL REFERENCES dbo.Suppliers(Id),
    [UnitId] int NOT NULL REFERENCES dbo.Units(Id),
    [Price] decimal(12,2) NOT NULL,
    [Discount] int NOT NULL,
    [SizeRange] nvarchar(30) NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [Photo] nvarchar(260) NULL
);
CREATE TABLE dbo.Stocks (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [ProductId] int NOT NULL REFERENCES dbo.Products(Id),
    [Size] int NULL,
    [Quantity] int NOT NULL
);
CREATE TABLE dbo.PickupPoints (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Address] nvarchar(300) NOT NULL
);
CREATE TABLE dbo.Statuses (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [Name] nvarchar(80) NOT NULL
);
CREATE TABLE dbo.Orders (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [PersonId] int NOT NULL REFERENCES dbo.People(Id),
    [PickupPointId] int NOT NULL REFERENCES dbo.PickupPoints(Id),
    [StatusId] int NOT NULL REFERENCES dbo.Statuses(Id),
    [OrderDate] date NULL,
    [DeliveryDate] date NOT NULL,
    [PickupCode] int NOT NULL
);
CREATE TABLE dbo.OrderItems (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [OrderId] int NOT NULL REFERENCES dbo.Orders(Id),
    [StockId] int NOT NULL REFERENCES dbo.Stocks(Id),
    [Quantity] int NOT NULL
);
ALTER TABLE Products ADD CONSTRAINT UQ_Products_Article UNIQUE(Article), CONSTRAINT CK_Products_Price CHECK(Price>=0), CONSTRAINT CK_Products_Discount CHECK(Discount BETWEEN 0 AND 100);
ALTER TABLE Users ADD CONSTRAINT UQ_Users_Login UNIQUE(Login);
ALTER TABLE Stocks ADD CONSTRAINT UQ_Stocks_Size UNIQUE(ProductId,Size), CONSTRAINT CK_Stocks_Quantity CHECK(Quantity>=0 AND ((Size IS NULL AND Quantity=0) OR (Size IS NOT NULL AND Size>0)));
ALTER TABLE OrderItems ADD CONSTRAINT UQ_OrderItems_Stock UNIQUE(OrderId,StockId), CONSTRAINT CK_OrderItems_Quantity CHECK(Quantity>0);
COMMIT;
GO
