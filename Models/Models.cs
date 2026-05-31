using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace AgriShop.Models
{
    // ─── Identity ───────────────────────────────────────────
    public class ApplicationUser : IdentityUser
    {
        [Required, MaxLength(100)] public string FullName { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public string? ProfileImage { get; set; }
    }

    // ─── Category ───────────────────────────────────────────
    public class Category
    {
        public int Id { get; set; }
        [Required, MaxLength(100)] public string Name { get; set; } = "";
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    // ─── Company ────────────────────────────────────────────
    public class Company
    {
        public int Id { get; set; }
        [Required, MaxLength(150)] public string Name { get; set; } = "";
        [MaxLength(200)] public string? Address { get; set; }
        [MaxLength(20)] public string? Phone { get; set; }
        [MaxLength(100)] public string? Email { get; set; }
        [MaxLength(30)] public string? GSTNumber { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    // ─── Supplier ───────────────────────────────────────────
    public class Supplier
    {
        public int Id { get; set; }
        [Required, MaxLength(150)] public string Name { get; set; } = "";
        [MaxLength(200)] public string? Address { get; set; }
        [MaxLength(20)] public string? Phone { get; set; }
        [MaxLength(100)] public string? Email { get; set; }
        [MaxLength(30)] public string? GSTNumber { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal OpeningBalance { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
    }

    // ─── Customer ───────────────────────────────────────────
    public class Customer
    {
        public int Id { get; set; }
        [Required, MaxLength(150)] public string Name { get; set; } = "";
        [MaxLength(200)] public string? Address { get; set; }
        [MaxLength(20)] public string? Phone { get; set; }
        [MaxLength(100)] public string? Email { get; set; }
        [MaxLength(30)] public string? GSTNumber { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal OpeningBalance { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    }

    // ─── Product ────────────────────────────────────────────
    public class Product
    {
        public int Id { get; set; }
        [Required, MaxLength(200)] public string Name { get; set; } = "";
        [MaxLength(500)] public string? Description { get; set; }
        [MaxLength(50)] public string? SKU { get; set; }
        [MaxLength(50)] public string? Barcode { get; set; }
        [MaxLength(50)] public string? BatchNumber { get; set; }
        public int CategoryId { get; set; }
        public int CompanyId { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal PurchasePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal SalePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal MRP { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal GSTRate { get; set; } = 5;
        public int CurrentStock { get; set; }
        public int MinStockLevel { get; set; } = 10;
        [MaxLength(50)] public string? Unit { get; set; } = "Kg";
        public DateTime? ExpiryDate { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public string? ImagePath { get; set; }
        public Category? Category { get; set; }
        public Company? Company { get; set; }
        public ICollection<PurchaseDetail> PurchaseDetails { get; set; } = new List<PurchaseDetail>();
        public ICollection<SaleDetail> SaleDetails { get; set; } = new List<SaleDetail>();
        public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();
    }

    // ─── Purchase ───────────────────────────────────────────
    public class Purchase
    {
        public int Id { get; set; }
        [Required, MaxLength(50)] public string PurchaseNumber { get; set; } = "";
        public int SupplierId { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        [MaxLength(100)] public string? InvoiceNumber { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal SubTotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DiscountAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TaxAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal PaidAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DueAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public PurchaseStatus Status { get; set; } = PurchaseStatus.Received;
        public string? Notes { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public Supplier? Supplier { get; set; }
        public ICollection<PurchaseDetail> PurchaseDetails { get; set; } = new List<PurchaseDetail>();
    }

    public class PurchaseDetail
    {
        public int Id { get; set; }
        public int PurchaseId { get; set; }
        public int ProductId { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Quantity { get; set; }
        [MaxLength(50)] public string? Unit { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal PurchasePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal MRP { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal DiscountPercent { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DiscountAmount { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal GSTRate { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal GSTAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TotalPrice { get; set; }
        [MaxLength(50)] public string? BatchNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public Purchase? Purchase { get; set; }
        public Product? Product { get; set; }
    }

    // ─── Sale ───────────────────────────────────────────────
    public class Sale
    {
        public int Id { get; set; }
        [Required, MaxLength(50)] public string InvoiceNumber { get; set; } = "";
        public int? CustomerId { get; set; }
        public DateTime SaleDate { get; set; } = DateTime.Now;
        [Column(TypeName = "decimal(18,2)")] public decimal SubTotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DiscountAmount { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal DiscountPercent { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TaxAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal PaidAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DueAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal ChangeAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public SaleStatus Status { get; set; } = SaleStatus.Completed;
        public string? Notes { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public Customer? Customer { get; set; }
        public ICollection<SaleDetail> SaleDetails { get; set; } = new List<SaleDetail>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public class SaleDetail
    {
        public int Id { get; set; }
        public int SaleId { get; set; }
        public int ProductId { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Quantity { get; set; }
        [MaxLength(50)] public string? Unit { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal SalePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal MRP { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal DiscountPercent { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DiscountAmount { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal GSTRate { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal GSTAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TotalPrice { get; set; }
        public Sale? Sale { get; set; }
        public Product? Product { get; set; }
    }

    // ─── Stock Transaction ───────────────────────────────────
    public class StockTransaction
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public TransactionType TransactionType { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Quantity { get; set; }
        public int BalanceAfter { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Remarks { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public Product? Product { get; set; }
    }

    // ─── Payment ─────────────────────────────────────────────
    public class Payment
    {
        public int Id { get; set; }
        public int? SaleId { get; set; }
        public int? CustomerId { get; set; }
        public int? SupplierId { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        [MaxLength(100)] public string? ReferenceNumber { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.Now;
        public string? Notes { get; set; }
        public string? CreatedBy { get; set; }
        public Sale? Sale { get; set; }
    }

    // ─── Expense ─────────────────────────────────────────────
    public class Expense
    {
        public int Id { get; set; }
        [Required, MaxLength(200)] public string Title { get; set; } = "";
        [MaxLength(100)] public string? Category { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
        public DateTime ExpenseDate { get; set; } = DateTime.Now;
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public string? Notes { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    // ─── Enums ───────────────────────────────────────────────
    public enum PaymentMethod { Cash, Online, Card, Cheque, UPI }
    public enum PurchaseStatus { Ordered, Received, Returned, Cancelled }
    public enum SaleStatus { Completed, Returned, Cancelled }
    public enum TransactionType { Purchase, Sale, Adjustment, Return, Opening }
}
