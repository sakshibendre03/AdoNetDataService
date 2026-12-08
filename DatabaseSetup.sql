CREATE DATABASE StoreDb;
GO
USE StoreDb;
GO

CREATE TABLE Products (
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Category NVARCHAR(50) NOT NULL,
    Price DECIMAL(18, 2) NOT NULL CHECK (Price >= 0),
    StockQuantity INT NOT NULL CHECK (StockQuantity >= 0),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Orders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL FOREIGN KEY REFERENCES Products(ProductId),
    Quantity INT NOT NULL CHECK (Quantity > 0),
    TotalAmount DECIMAL(18, 2) NOT NULL,
    OrderDate DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE InventoryLogs (
    LogId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL FOREIGN KEY REFERENCES Products(ProductId),
    ChangeAmount INT NOT NULL,
    Reason NVARCHAR(200) NOT NULL,
    LoggedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

INSERT INTO Products (Name, Category, Price, StockQuantity) VALUES
('Mechanical Keyboard', 'Peripherals', 120.00, 50),
('Wireless Ergonomic Mouse', 'Peripherals', 65.00, 100),
('27-inch 4K Monitor', 'Displays', 350.00, 25);
