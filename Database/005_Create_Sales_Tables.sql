
USE SevenElevenDB;
GO

-- Create Sale
IF OBJECT_ID('dbo.Sale', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Sale (
        SaleId INT PRIMARY KEY IDENTITY(1,1),
        StoreId INT NOT NULL,
        SaleDate DATETIME2 NOT NULL
            DEFAULT SYSDATETIME(),

        CONSTRAINT FK_Sale_Store
            FOREIGN KEY (StoreId)
            REFERENCES dbo.Store(StoreId)
    );
END
GO

-- Create SaleLine
IF OBJECT_ID('dbo.SaleLine', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SaleLine (
        SaleLineId INT PRIMARY KEY IDENTITY(1,1),
        SaleId INT NOT NULL,
        ProductId INT NOT NULL,
        Quantity INT NOT NULL,
        SalePrice DECIMAL(10,2) NOT NULL,

        CONSTRAINT FK_SaleLine_Sale
            FOREIGN KEY (SaleId)
            REFERENCES dbo.Sale(SaleId),

        CONSTRAINT FK_SaleLine_Product
            FOREIGN KEY (ProductId)
            REFERENCES dbo.Product(ProductId),

        CONSTRAINT CK_SaleLine_Quantity
            CHECK (Quantity > 0),

        CONSTRAINT CK_SaleLine_Price
            CHECK (SalePrice >= 0)
    );
END
GO
