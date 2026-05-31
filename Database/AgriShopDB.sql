-- ============================================================
--  AgriShop Database Script
--  Run this ONLY if you prefer manual DB setup over EF Migrations
--  Otherwise, the app auto-creates tables via EF Core migrations
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'AgriShopDB')
    CREATE DATABASE AgriShopDB;
GO

USE AgriShopDB;
GO

-- ─── Identity Tables are created automatically by EF Core ───

-- Stored Procedure: Daily Sales Summary
CREATE OR ALTER PROCEDURE sp_DailySalesSummary
    @Date DATE
AS
BEGIN
    SELECT
        COUNT(*)                    AS TotalBills,
        SUM(TotalAmount)            AS TotalRevenue,
        SUM(TaxAmount)              AS TotalGST,
        SUM(DiscountAmount)         AS TotalDiscount,
        SUM(PaidAmount)             AS TotalCollected,
        SUM(DueAmount)              AS TotalPending,
        SUM(CASE WHEN PaymentMethod = 0 THEN PaidAmount ELSE 0 END) AS CashAmount,
        SUM(CASE WHEN PaymentMethod = 4 THEN PaidAmount ELSE 0 END) AS UPIAmount,
        SUM(CASE WHEN PaymentMethod = 1 THEN PaidAmount ELSE 0 END) AS OnlineAmount
    FROM Sales
    WHERE CAST(SaleDate AS DATE) = @Date
      AND Status = 0;
END
GO

-- Stored Procedure: Product-wise Sales Report
CREATE OR ALTER PROCEDURE sp_ProductSalesReport
    @FromDate DATE,
    @ToDate DATE
AS
BEGIN
    SELECT
        p.Id           AS ProductId,
        p.Name         AS ProductName,
        c.Name         AS CategoryName,
        SUM(sd.Quantity)     AS TotalQtySold,
        p.Unit,
        AVG(sd.SalePrice)    AS AvgSalePrice,
        SUM(sd.TotalPrice)   AS TotalRevenue,
        SUM(sd.Quantity * p.PurchasePrice) AS TotalCost,
        SUM(sd.TotalPrice) - SUM(sd.Quantity * p.PurchasePrice) AS GrossProfit
    FROM SaleDetails sd
    INNER JOIN Products p  ON sd.ProductId = p.Id
    INNER JOIN Categories c ON p.CategoryId = c.Id
    INNER JOIN Sales s      ON sd.SaleId = s.Id
    WHERE CAST(s.SaleDate AS DATE) BETWEEN @FromDate AND @ToDate
      AND s.Status = 0
    GROUP BY p.Id, p.Name, c.Name, p.Unit, p.PurchasePrice
    ORDER BY TotalRevenue DESC;
END
GO

-- Stored Procedure: Stock Valuation
CREATE OR ALTER PROCEDURE sp_StockValuation
AS
BEGIN
    SELECT
        p.Id,
        p.Name                                  AS ProductName,
        c.Name                                  AS Category,
        comp.Name                               AS Company,
        p.CurrentStock,
        p.Unit,
        p.PurchasePrice,
        p.SalePrice,
        p.MRP,
        (p.CurrentStock * p.PurchasePrice)      AS StockValueAtCost,
        (p.CurrentStock * p.SalePrice)          AS StockValueAtSalePrice,
        (p.CurrentStock * p.MRP)                AS StockValueAtMRP,
        p.MinStockLevel,
        CASE
            WHEN p.CurrentStock = 0 THEN 'Out of Stock'
            WHEN p.CurrentStock <= p.MinStockLevel THEN 'Low Stock'
            ELSE 'In Stock'
        END AS StockStatus,
        p.ExpiryDate,
        DATEDIFF(DAY, GETDATE(), p.ExpiryDate) AS DaysToExpiry
    FROM Products p
    INNER JOIN Categories c  ON p.CategoryId = c.Id
    INNER JOIN Companies comp ON p.CompanyId = comp.Id
    WHERE p.IsActive = 1
    ORDER BY p.Name;
END
GO

-- Stored Procedure: Profit & Loss by Period
CREATE OR ALTER PROCEDURE sp_ProfitLoss
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    DECLARE @TotalSales     DECIMAL(18,2);
    DECLARE @TotalPurchases DECIMAL(18,2);
    DECLARE @TotalExpenses  DECIMAL(18,2);

    SELECT @TotalSales = ISNULL(SUM(TotalAmount), 0)
    FROM Sales
    WHERE CAST(SaleDate AS DATE) BETWEEN @FromDate AND @ToDate AND Status = 0;

    SELECT @TotalPurchases = ISNULL(SUM(TotalAmount), 0)
    FROM Purchases
    WHERE CAST(PurchaseDate AS DATE) BETWEEN @FromDate AND @ToDate;

    SELECT @TotalExpenses = ISNULL(SUM(Amount), 0)
    FROM Expenses
    WHERE CAST(ExpenseDate AS DATE) BETWEEN @FromDate AND @ToDate;

    SELECT
        @TotalSales                                AS TotalSales,
        @TotalPurchases                            AS TotalPurchases,
        @TotalExpenses                             AS TotalExpenses,
        (@TotalSales - @TotalPurchases)            AS GrossProfit,
        (@TotalSales - @TotalPurchases - @TotalExpenses) AS NetProfit,
        CASE WHEN @TotalSales > 0
             THEN ROUND((@TotalSales - @TotalPurchases - @TotalExpenses) / @TotalSales * 100, 2)
             ELSE 0 END                            AS ProfitPercent;
END
GO

-- Stored Procedure: Customer Ledger
CREATE OR ALTER PROCEDURE sp_CustomerLedger
    @CustomerId INT
AS
BEGIN
    SELECT
        s.InvoiceNumber,
        s.SaleDate,
        s.TotalAmount,
        s.PaidAmount,
        s.DueAmount,
        s.PaymentMethod,
        s.Status
    FROM Sales s
    WHERE s.CustomerId = @CustomerId
    ORDER BY s.SaleDate DESC;
END
GO

-- View: Low Stock Products
CREATE OR ALTER VIEW vw_LowStockProducts AS
SELECT
    p.Id,
    p.Name         AS ProductName,
    c.Name         AS Category,
    p.CurrentStock,
    p.MinStockLevel,
    p.Unit,
    p.ExpiryDate,
    CASE WHEN p.CurrentStock = 0 THEN 'Out of Stock' ELSE 'Low Stock' END AS Status
FROM Products p
INNER JOIN Categories c ON p.CategoryId = c.Id
WHERE p.IsActive = 1
  AND p.CurrentStock <= p.MinStockLevel;
GO

-- View: Expiring Products
CREATE OR ALTER VIEW vw_ExpiringProducts AS
SELECT
    p.Id,
    p.Name          AS ProductName,
    c.Name          AS Category,
    p.CurrentStock,
    p.Unit,
    p.ExpiryDate,
    DATEDIFF(DAY, GETDATE(), p.ExpiryDate) AS DaysToExpiry
FROM Products p
INNER JOIN Categories c ON p.CategoryId = c.Id
WHERE p.IsActive = 1
  AND p.ExpiryDate IS NOT NULL
  AND p.ExpiryDate <= DATEADD(DAY, 60, GETDATE())
GO

PRINT 'AgriShop database objects created successfully!';
GO
