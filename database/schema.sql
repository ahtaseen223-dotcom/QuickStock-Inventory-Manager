-- ============================================================================
-- QuickStock Inventory Management System — Microsoft SQL Server Schema
-- Target: SQL Server 2019+ / SQL Server Express / LocalDB
-- Author: Taseen Ahmed (CSE, AIUB)
-- ============================================================================

IF DB_ID(N'QuickStockDB') IS NULL
BEGIN
    CREATE DATABASE QuickStockDB;
END
GO

USE QuickStockDB;
GO

-- ----------------------------------------------------------------------------
-- 1. Products Table
-- ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        ProductId         INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        SKU               NVARCHAR(40)      NOT NULL,
        Name              NVARCHAR(150)     NOT NULL,
        Category          NVARCHAR(80)      NOT NULL,
        Supplier          NVARCHAR(120)     NOT NULL DEFAULT (N'General Supplier'),
        UnitPrice         DECIMAL(12, 2)    NOT NULL,
        Quantity          INT               NOT NULL DEFAULT (0),
        ReorderThreshold  INT               NOT NULL DEFAULT (10),
        CreatedAt         DATETIME2(0)      NOT NULL DEFAULT (SYSUTCDATETIME()),
        UpdatedAt         DATETIME2(0)      NOT NULL DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT UQ_Products_SKU              UNIQUE (SKU),
        CONSTRAINT CK_Products_UnitPrice        CHECK (UnitPrice >= 0),
        CONSTRAINT CK_Products_Quantity         CHECK (Quantity >= 0),
        CONSTRAINT CK_Products_ReorderThreshold CHECK (ReorderThreshold >= 0)
    );

    CREATE INDEX IX_Products_Category ON dbo.Products (Category);
    CREATE INDEX IX_Products_LowStock ON dbo.Products (Quantity, ReorderThreshold);
END
GO

-- ----------------------------------------------------------------------------
-- 2. StockTransactions Table (Audit Trail for Stock Movements)
-- ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.StockTransactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockTransactions (
        TransactionId     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ProductId         INT               NOT NULL,
        ChangeAmount      INT               NOT NULL,
        QuantityAfter     INT               NOT NULL,
        TransactionType   NVARCHAR(20)      NOT NULL, -- INITIAL, RESTOCK, DEDUCT, ADJUSTMENT
        Notes             NVARCHAR(300)     NULL,
        OccurredAt        DATETIME2(0)      NOT NULL DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT FK_StockTransactions_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId) ON DELETE CASCADE,
        CONSTRAINT CK_StockTransactions_Type
            CHECK (TransactionType IN (N'INITIAL', N'RESTOCK', N'DEDUCT', N'ADJUSTMENT')),
        CONSTRAINT CK_StockTransactions_QtyAfter
            CHECK (QuantityAfter >= 0)
    );

    CREATE INDEX IX_StockTransactions_ProductId ON dbo.StockTransactions (ProductId, OccurredAt DESC);
END
GO

-- ----------------------------------------------------------------------------
-- 3. Low-Stock Monitoring View
-- ----------------------------------------------------------------------------
CREATE OR ALTER VIEW dbo.vw_LowStockProducts
AS
SELECT
    p.ProductId,
    p.SKU,
    p.Name,
    p.Category,
    p.Supplier,
    p.UnitPrice,
    p.Quantity,
    p.ReorderThreshold,
    CASE
        WHEN p.Quantity = 0 THEN N'OUT_OF_STOCK'
        WHEN p.Quantity <= (p.ReorderThreshold / 2) THEN N'CRITICAL'
        ELSE N'LOW'
    END AS AlertSeverity,
    (p.ReorderThreshold - p.Quantity) AS ShortageUnits,
    p.UpdatedAt
FROM dbo.Products p
WHERE p.Quantity <= p.ReorderThreshold;
GO

-- ----------------------------------------------------------------------------
-- 4. Transactional Stock Adjustment Stored Procedure
-- ----------------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.sp_AdjustProductStock
    @ProductId        INT,
    @ChangeAmount     INT,
    @TransactionType  NVARCHAR(20),
    @Notes            NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @CurrentQty INT;
    SELECT @CurrentQty = Quantity
    FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
    WHERE ProductId = @ProductId;

    IF @CurrentQty IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50001, 'Product not found.', 1;
    END

    DECLARE @NewQty INT = @CurrentQty + @ChangeAmount;
    IF @NewQty < 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50002, 'Insufficient stock for requested deduction.', 1;
    END

    UPDATE dbo.Products
    SET Quantity  = @NewQty,
        UpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId;

    INSERT INTO dbo.StockTransactions (ProductId, ChangeAmount, QuantityAfter, TransactionType, Notes)
    VALUES (@ProductId, @ChangeAmount, @NewQty, @TransactionType, @Notes);

    COMMIT TRANSACTION;

    SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
    FROM dbo.Products
    WHERE ProductId = @ProductId;
END
GO
