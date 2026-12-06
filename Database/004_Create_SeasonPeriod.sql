USE SevenElevenDB;
GO

-- UC5: Vælg dato for sæsonvare
-- Product 1 — 0..* SeasonPeriod
IF OBJECT_ID(N'dbo.SeasonPeriod', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeasonPeriod (
        SeasonPeriodId INT PRIMARY KEY IDENTITY(1,1),
        ProductId INT NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,

        CONSTRAINT FK_SeasonPeriod_Product
            FOREIGN KEY (ProductId)
            REFERENCES dbo.Product(ProductId),

        CONSTRAINT CK_SeasonPeriod_Dates
            CHECK (EndDate >= StartDate)
    );
END;
GO

-- Testdata: Chocolate Bar er sæsonvare i julen
IF NOT EXISTS (SELECT 1 FROM dbo.SeasonPeriod)
BEGIN
    UPDATE dbo.Product SET IsSeasonal = 1 WHERE Barcode = '5700000000059';

    INSERT INTO dbo.SeasonPeriod (ProductId, StartDate, EndDate)
    SELECT ProductId, '2026-11-15', '2026-12-31'
    FROM dbo.Product
    WHERE Barcode = '5700000000059';
END;
GO
