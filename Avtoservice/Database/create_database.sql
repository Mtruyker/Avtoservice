IF DB_ID(N'DopolnenieAvtoDB') IS NULL
BEGIN
    CREATE DATABASE DopolnenieAvtoDB;
END
GO

USE DopolnenieAvtoDB;
GO

IF OBJECT_ID('dbo.OrderDetails', 'U') IS NOT NULL DROP TABLE dbo.OrderDetails;
IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID('dbo.Details', 'U') IS NOT NULL DROP TABLE dbo.Details;
IF OBJECT_ID('dbo.Cars', 'U') IS NOT NULL DROP TABLE dbo.Cars;
IF OBJECT_ID('dbo.Clients', 'U') IS NOT NULL DROP TABLE dbo.Clients;
GO

CREATE TABLE dbo.Clients (
    ClientID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20) NOT NULL DEFAULT N'',
    Email NVARCHAR(100) NOT NULL DEFAULT N'',
    Address NVARCHAR(200) NOT NULL DEFAULT N''
);
GO

CREATE TABLE dbo.Cars (
    CarID INT IDENTITY(1,1) PRIMARY KEY,
    Brand NVARCHAR(50) NOT NULL,
    Model NVARCHAR(50) NOT NULL,
    [Year] INT NOT NULL,
    BasePrice DECIMAL(12,2) NOT NULL CHECK (BasePrice >= 0)
);
GO

CREATE TABLE dbo.Details (
    DetailID INT IDENTITY(1,1) PRIMARY KEY,
    DetailName NVARCHAR(100) NOT NULL,
    Price DECIMAL(12,2) NOT NULL CHECK (Price >= 0),
    Description NVARCHAR(300) NOT NULL DEFAULT N''
);
GO

CREATE TABLE dbo.Orders (
    OrderID INT IDENTITY(1,1) PRIMARY KEY,
    ClientID INT NOT NULL,
    CarID INT NOT NULL,
    OrderDate DATE NOT NULL,
    TotalSum DECIMAL(12,2) NOT NULL CHECK (TotalSum >= 0),
    CONSTRAINT FK_Orders_Clients FOREIGN KEY (ClientID) REFERENCES dbo.Clients(ClientID),
    CONSTRAINT FK_Orders_Cars FOREIGN KEY (CarID) REFERENCES dbo.Cars(CarID)
);
GO

CREATE TABLE dbo.OrderDetails (
    OrderDetailID INT IDENTITY(1,1) PRIMARY KEY,
    OrderID INT NOT NULL,
    DetailID INT NOT NULL,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    Price DECIMAL(12,2) NOT NULL CHECK (Price >= 0),
    [Sum] DECIMAL(12,2) NOT NULL CHECK ([Sum] >= 0),
    CONSTRAINT FK_OrderDetails_Orders FOREIGN KEY (OrderID) REFERENCES dbo.Orders(OrderID) ON DELETE CASCADE,
    CONSTRAINT FK_OrderDetails_Details FOREIGN KEY (DetailID) REFERENCES dbo.Details(DetailID)
);
GO
