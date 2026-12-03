-- ============================================================================
-- QuickStock Inventory Management System — Sample Seed Data
-- Includes healthy stock, low-stock, critical, and out-of-stock records
-- so automated low-stock alerts can be tested immediately.
-- ============================================================================

USE QuickStockDB;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Products)
BEGIN
    INSERT INTO dbo.Products (SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold)
    VALUES
        (N'EL-1001', N'Logitech MX Master 3S Mouse',       N'Peripherals',  N'StarTech BD',       11500.00, 24, 10),
        (N'EL-1002', N'Keychron K2 Mechanical Keyboard',   N'Peripherals',  N'TechLand Dhaka',     9800.00,  6, 10),
        (N'EL-1003', N'Dell 24" IPS Full HD Monitor',      N'Monitors',     N'Ryans Computers',   22500.00, 14,  5),
        (N'EL-1004', N'Samsung 1TB NVMe SSD (980 PRO)',    N'Storage',      N'Global Brand Pvt',  13200.00,  3,  8),
        (N'EL-1005', N'UGREEN USB-C 7-in-1 Hub',           N'Accessories',  N'UCC Bangladesh',     3450.00, 42, 15),
        (N'EL-1006', N'TP-Link Archer AX55 Wi-Fi 6 Router',N'Networking',   N'Smart Tech BD',      7600.00,  0,  6),
        (N'EL-1007', N'Anker 65W GaN USB-C Charger',       N'Accessories',  N'StarTech BD',        4200.00, 18, 10),
        (N'EL-1008', N'Corsair Vengeance 16GB DDR5 RAM',   N'Components',   N'Ryans Computers',    6900.00,  4, 10),
        (N'OF-2001', N'A4 Printing Paper Ream (500 Sheets)',N'Office',      N'Bashundhara Paper',   620.00, 65, 20),
        (N'OF-2002', N'Thermal Barcode Label Roll (1000)', N'Office',       N'Dhaka Office Mart',   480.00,  5, 12);

    INSERT INTO dbo.StockTransactions (ProductId, ChangeAmount, QuantityAfter, TransactionType, Notes)
    SELECT ProductId, Quantity, Quantity, N'INITIAL', N'Initial inventory seed load'
    FROM dbo.Products;
END
GO
