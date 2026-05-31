using AgriShop.Models;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AgriShop.ViewModels
{
    public class DashboardViewModel
    {
        public decimal TodaySales { get; set; }
        public decimal MonthSales { get; set; }
        public decimal TodayPurchase { get; set; }
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiringCount { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalSuppliers { get; set; }
        public decimal TodayProfit { get; set; }
        public decimal MonthProfit { get; set; }
        public List<SaleChartData> WeeklySales { get; set; } = new();
        public List<CategoryStockData> CategoryStock { get; set; } = new();
        public List<Sale> RecentSales { get; set; } = new();
        public List<Product> LowStockProducts { get; set; } = new();
        public List<Product> ExpiringProducts { get; set; } = new();
    }

    public class SaleChartData { public string Date { get; set; } = ""; public decimal Amount { get; set; } }
    public class CategoryStockData { public string Category { get; set; } = ""; public int Count { get; set; } }

    public class LoginViewModel
    {
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
        [Display(Name = "Remember me")] public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required, MaxLength(100)] public string FullName { get; set; } = "";
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required, DataType(DataType.Password), MinLength(6)] public string Password { get; set; } = "";
        [Compare("Password")] public string ConfirmPassword { get; set; } = "";
        [Required] public string Role { get; set; } = "";
    }

    public class ProductViewModel
    {
        public int Id { get; set; }
        [Required, MaxLength(200)] public string Name { get; set; } = "";
        public string? Description { get; set; }
        [MaxLength(50)] public string? SKU { get; set; }
        [MaxLength(50)] public string? Barcode { get; set; }
        [MaxLength(50)] public string? BatchNumber { get; set; }
        [Required] public int CategoryId { get; set; }
        [Required] public int CompanyId { get; set; }
        [Required, Range(0, double.MaxValue)] public decimal PurchasePrice { get; set; }
        [Required, Range(0, double.MaxValue)] public decimal SalePrice { get; set; }
        [Required, Range(0, double.MaxValue)] public decimal MRP { get; set; }
        [Range(0, 100)] public decimal GSTRate { get; set; } = 5;
        public int CurrentStock { get; set; }
        public int MinStockLevel { get; set; } = 10;
        public string? Unit { get; set; } = "Kg";
        public DateTime? ExpiryDate { get; set; }
        public IFormFile? ImageFile { get; set; }
    }

    public class PurchaseViewModel
    {
        public int Id { get; set; }
        public string PurchaseNumber { get; set; } = "";
        [Required] public int SupplierId { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public string? InvoiceNumber { get; set; }
        public decimal DiscountAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public string? Notes { get; set; }
        public decimal PaidAmount { get; set; }
        public List<PurchaseDetailViewModel> Items { get; set; } = new();
    }

    public class PurchaseDetailViewModel
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public decimal Quantity { get; set; }
        public string? Unit { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal MRP { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal GSTRate { get; set; }
        public string? BatchNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }

    public class SaleViewModel
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = "";
        public int? CustomerId { get; set; }
        public DateTime SaleDate { get; set; } = DateTime.Now;
        public decimal DiscountPercent { get; set; }
        public decimal DiscountAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public string? Notes { get; set; }
        public decimal PaidAmount { get; set; }
        public List<SaleDetailViewModel> Items { get; set; } = new();
    }

    public class SaleDetailViewModel
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public decimal Quantity { get; set; }
        public string? Unit { get; set; }
        public decimal SalePrice { get; set; }
        public decimal MRP { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal GSTRate { get; set; }
    }

    public class ReportFilterViewModel
    {
        public DateTime FromDate { get; set; } = DateTime.Now.AddDays(-30);
        public DateTime ToDate { get; set; } = DateTime.Now;
        public int? CategoryId { get; set; }
        public int? ProductId { get; set; }
        public int? CustomerId { get; set; }
        public int? SupplierId { get; set; }
        public string? ReportType { get; set; }
    }

    public class SalesReportViewModel
    {
        public ReportFilterViewModel Filter { get; set; } = new();
        public List<Sale> Sales { get; set; } = new();
        public decimal TotalAmount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalDiscount { get; set; }
        public int TotalInvoices { get; set; }
    }

    public class PurchaseReportViewModel
    {
        public ReportFilterViewModel Filter { get; set; } = new();
        public List<Purchase> Purchases { get; set; } = new();
        public decimal TotalAmount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalDiscount { get; set; }
        public int TotalOrders { get; set; }
    }

    public class ProfitLossViewModel
    {
        public ReportFilterViewModel Filter { get; set; } = new();
        public decimal TotalSales { get; set; }
        public decimal TotalPurchases { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal GrossProfit { get; set; }
        public decimal NetProfit { get; set; }
        public decimal ProfitPercent { get; set; }
        public List<ProductProfitItem> ProductWiseProfit { get; set; } = new();
    }

    public class ProductProfitItem
    {
        public string ProductName { get; set; } = "";
        public decimal QuantitySold { get; set; }
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public decimal Profit { get; set; }
    }

    public class StockReportViewModel
    {
        public List<Product> Products { get; set; } = new();
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int ExpiringCount { get; set; }
    }

    public class UserManageViewModel
    {
        public string Id { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
