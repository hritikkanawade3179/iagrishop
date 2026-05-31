using AgriShop.Data;
using AgriShop.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AgriShop.Repositories
{
    // ─── Interfaces ─────────────────────────────────────────
    public interface IProductRepository
    {
        Task<IEnumerable<Product>> GetAllAsync();
        Task<Product?> GetByIdAsync(int id);
        Task<Product?> GetByBarcodeAsync(string barcode);
        Task<IEnumerable<Product>> GetLowStockAsync();
        Task<IEnumerable<Product>> GetExpiringAsync(int days = 30);
        Task<Product> CreateAsync(Product product);
        Task UpdateAsync(Product product);
        Task DeleteAsync(int id);
        Task UpdateStockAsync(int id, int qty);
        Task<IEnumerable<Product>> SearchAsync(string term);
    }

    public interface ICategoryRepository
    {
        Task<IEnumerable<Category>> GetAllAsync();
        Task<Category?> GetByIdAsync(int id);
        Task<Category> CreateAsync(Category category);
        Task UpdateAsync(Category category);
        Task DeleteAsync(int id);
    }

    public interface ICompanyRepository
    {
        Task<IEnumerable<Company>> GetAllAsync();
        Task<Company?> GetByIdAsync(int id);
        Task<Company> CreateAsync(Company company);
        Task UpdateAsync(Company company);
        Task DeleteAsync(int id);
    }

    public interface ISupplierRepository
    {
        Task<IEnumerable<Supplier>> GetAllAsync();
        Task<Supplier?> GetByIdAsync(int id);
        Task<Supplier> CreateAsync(Supplier supplier);
        Task UpdateAsync(Supplier supplier);
        Task DeleteAsync(int id);
    }

    public interface ICustomerRepository
    {
        Task<IEnumerable<Customer>> GetAllAsync();
        Task<Customer?> GetByIdAsync(int id);
        Task<Customer> CreateAsync(Customer customer);
        Task UpdateAsync(Customer customer);
        Task DeleteAsync(int id);
        Task<IEnumerable<Sale>> GetPurchaseHistoryAsync(int customerId);
    }

    public interface IPurchaseRepository
    {
        Task<IEnumerable<Purchase>> GetAllAsync();
        Task<Purchase?> GetByIdAsync(int id);
        Task<IEnumerable<Purchase>> GetByDateRangeAsync(DateTime from, DateTime to);
        Task<Purchase> CreateAsync(Purchase purchase);
        Task UpdateAsync(Purchase purchase);
        Task DeleteAsync(int id);
        Task<string> GeneratePurchaseNumberAsync();
    }

    public interface ISaleRepository
    {
        Task<IEnumerable<Sale>> GetAllAsync();
        Task<Sale?> GetByIdAsync(int id);
        Task<IEnumerable<Sale>> GetByDateRangeAsync(DateTime from, DateTime to);
        Task<Sale> CreateAsync(Sale sale);
        Task UpdateAsync(Sale sale);
        Task DeleteAsync(int id);
        Task<string> GenerateInvoiceNumberAsync();
        Task<decimal> GetTodaySalesAsync();
        Task<decimal> GetMonthSalesAsync();
    }

    public interface IStockRepository
    {
        Task<IEnumerable<StockTransaction>> GetAllAsync();
        Task<IEnumerable<StockTransaction>> GetByProductAsync(int productId);
        Task<IEnumerable<StockTransaction>> GetByDateRangeAsync(DateTime from, DateTime to);
        Task<StockTransaction> CreateAsync(StockTransaction transaction);
    }

    public interface IPaymentRepository
    {
        Task<IEnumerable<Payment>> GetAllAsync();
        Task<Payment> CreateAsync(Payment payment);
        Task<IEnumerable<Payment>> GetBySaleAsync(int saleId);
    }

    public interface IExpenseRepository
    {
        Task<IEnumerable<Expense>> GetAllAsync();
        Task<Expense?> GetByIdAsync(int id);
        Task<Expense> CreateAsync(Expense expense);
        Task UpdateAsync(Expense expense);
        Task DeleteAsync(int id);
        Task<IEnumerable<Expense>> GetByDateRangeAsync(DateTime from, DateTime to);
    }

    // ─── Implementations ─────────────────────────────────────

    public class ProductRepository : IProductRepository
    {
        private readonly ApplicationDbContext _ctx;
        public ProductRepository(ApplicationDbContext ctx) => _ctx = ctx;

        public async Task<IEnumerable<Product>> GetAllAsync() =>
            await _ctx.Products.Include(p => p.Category).Include(p => p.Company)
                .Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();

        public async Task<Product?> GetByIdAsync(int id) =>
            await _ctx.Products.Include(p => p.Category).Include(p => p.Company)
                .FirstOrDefaultAsync(p => p.Id == id);

        public async Task<Product?> GetByBarcodeAsync(string barcode) =>
            await _ctx.Products.Include(p => p.Category).Include(p => p.Company)
                .FirstOrDefaultAsync(p => p.Barcode == barcode && p.IsActive);

        public async Task<IEnumerable<Product>> GetLowStockAsync() =>
            await _ctx.Products.Include(p => p.Category)
                .Where(p => p.IsActive && p.CurrentStock <= p.MinStockLevel).ToListAsync();

        public async Task<IEnumerable<Product>> GetExpiringAsync(int days = 30) =>
            await _ctx.Products.Include(p => p.Category)
                .Where(p => p.IsActive && p.ExpiryDate != null && p.ExpiryDate <= DateTime.Now.AddDays(days)).ToListAsync();

        public async Task<Product> CreateAsync(Product product)
        {
            _ctx.Products.Add(product);
            await _ctx.SaveChangesAsync();
            return product;
        }

        public async Task UpdateAsync(Product product)
        {
            _ctx.Products.Update(product);
            await _ctx.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var p = await _ctx.Products.FindAsync(id);
            if (p != null) { p.IsActive = false; await _ctx.SaveChangesAsync(); }
        }

        public async Task UpdateStockAsync(int id, int qty)
        {
            var p = await _ctx.Products.FindAsync(id);
            if (p != null) { p.CurrentStock += qty; await _ctx.SaveChangesAsync(); }
        }

        public async Task<IEnumerable<Product>> SearchAsync(string term) =>
            await _ctx.Products.Include(p => p.Category).Include(p => p.Company)
                .Where(p => p.IsActive && (p.Name.Contains(term) || (p.SKU != null && p.SKU.Contains(term)) || (p.Barcode != null && p.Barcode.Contains(term))))
                .Take(20).ToListAsync();
    }

    public class CategoryRepository : ICategoryRepository
    {
        private readonly ApplicationDbContext _ctx;
        public CategoryRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<Category>> GetAllAsync() => await _ctx.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        public async Task<Category?> GetByIdAsync(int id) => await _ctx.Categories.FindAsync(id);
        public async Task<Category> CreateAsync(Category c) { _ctx.Categories.Add(c); await _ctx.SaveChangesAsync(); return c; }
        public async Task UpdateAsync(Category c) { _ctx.Categories.Update(c); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var c = await _ctx.Categories.FindAsync(id); if (c != null) { c.IsActive = false; await _ctx.SaveChangesAsync(); } }
    }

    public class CompanyRepository : ICompanyRepository
    {
        private readonly ApplicationDbContext _ctx;
        public CompanyRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<Company>> GetAllAsync() => await _ctx.Companies.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        public async Task<Company?> GetByIdAsync(int id) => await _ctx.Companies.FindAsync(id);
        public async Task<Company> CreateAsync(Company c) { _ctx.Companies.Add(c); await _ctx.SaveChangesAsync(); return c; }
        public async Task UpdateAsync(Company c) { _ctx.Companies.Update(c); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var c = await _ctx.Companies.FindAsync(id); if (c != null) { c.IsActive = false; await _ctx.SaveChangesAsync(); } }
    }

    public class SupplierRepository : ISupplierRepository
    {
        private readonly ApplicationDbContext _ctx;
        public SupplierRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<Supplier>> GetAllAsync() => await _ctx.Suppliers.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();
        public async Task<Supplier?> GetByIdAsync(int id) => await _ctx.Suppliers.FindAsync(id);
        public async Task<Supplier> CreateAsync(Supplier s) { _ctx.Suppliers.Add(s); await _ctx.SaveChangesAsync(); return s; }
        public async Task UpdateAsync(Supplier s) { _ctx.Suppliers.Update(s); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var s = await _ctx.Suppliers.FindAsync(id); if (s != null) { s.IsActive = false; await _ctx.SaveChangesAsync(); } }
    }

    public class CustomerRepository : ICustomerRepository
    {
        private readonly ApplicationDbContext _ctx;
        public CustomerRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<Customer>> GetAllAsync() => await _ctx.Customers.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        public async Task<Customer?> GetByIdAsync(int id) => await _ctx.Customers.FindAsync(id);
        public async Task<Customer> CreateAsync(Customer c) { _ctx.Customers.Add(c); await _ctx.SaveChangesAsync(); return c; }
        public async Task UpdateAsync(Customer c) { _ctx.Customers.Update(c); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var c = await _ctx.Customers.FindAsync(id); if (c != null) { c.IsActive = false; await _ctx.SaveChangesAsync(); } }
        public async Task<IEnumerable<Sale>> GetPurchaseHistoryAsync(int customerId) =>
            await _ctx.Sales.Include(s => s.SaleDetails).ThenInclude(sd => sd.Product)
                .Where(s => s.CustomerId == customerId && s.Status == SaleStatus.Completed)
                .OrderByDescending(s => s.SaleDate).ToListAsync();
    }

    public class PurchaseRepository : IPurchaseRepository
    {
        private readonly ApplicationDbContext _ctx;
        public PurchaseRepository(ApplicationDbContext ctx) => _ctx = ctx;

        public async Task<IEnumerable<Purchase>> GetAllAsync() =>
            await _ctx.Purchases.Include(p => p.Supplier).Include(p => p.PurchaseDetails).ThenInclude(pd => pd.Product)
                .OrderByDescending(p => p.PurchaseDate).ToListAsync();

        public async Task<Purchase?> GetByIdAsync(int id) =>
            await _ctx.Purchases.Include(p => p.Supplier).Include(p => p.PurchaseDetails).ThenInclude(pd => pd.Product)
                .FirstOrDefaultAsync(p => p.Id == id);

        public async Task<IEnumerable<Purchase>> GetByDateRangeAsync(DateTime from, DateTime to) =>
            await _ctx.Purchases.Include(p => p.Supplier)
                .Where(p => p.PurchaseDate.Date >= from.Date && p.PurchaseDate.Date <= to.Date)
                .OrderByDescending(p => p.PurchaseDate).ToListAsync();

        public async Task<Purchase> CreateAsync(Purchase purchase) { _ctx.Purchases.Add(purchase); await _ctx.SaveChangesAsync(); return purchase; }
        public async Task UpdateAsync(Purchase purchase) { _ctx.Purchases.Update(purchase); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var p = await _ctx.Purchases.FindAsync(id); if (p != null) { _ctx.Purchases.Remove(p); await _ctx.SaveChangesAsync(); } }

        public async Task<string> GeneratePurchaseNumberAsync()
        {
            var last = await _ctx.Purchases.OrderByDescending(p => p.Id).FirstOrDefaultAsync();
            var num = last == null ? 1 : int.Parse(last.PurchaseNumber.Replace("PUR", "")) + 1;
            return $"PUR{num:D5}";
        }
    }

    public class SaleRepository : ISaleRepository
    {
        private readonly ApplicationDbContext _ctx;
        public SaleRepository(ApplicationDbContext ctx) => _ctx = ctx;

        public async Task<IEnumerable<Sale>> GetAllAsync() =>
            await _ctx.Sales.Include(s => s.Customer).Include(s => s.SaleDetails).ThenInclude(sd => sd.Product)
                .OrderByDescending(s => s.SaleDate).ToListAsync();

        public async Task<Sale?> GetByIdAsync(int id) =>
            await _ctx.Sales.Include(s => s.Customer).Include(s => s.SaleDetails).ThenInclude(sd => sd.Product)
                .Include(s => s.Payments).FirstOrDefaultAsync(s => s.Id == id);

        public async Task<IEnumerable<Sale>> GetByDateRangeAsync(DateTime from, DateTime to) =>
            await _ctx.Sales.Include(s => s.Customer).Include(s => s.SaleDetails).ThenInclude(sd => sd.Product)
                .Where(s => s.SaleDate.Date >= from.Date && s.SaleDate.Date <= to.Date && s.Status == SaleStatus.Completed)
                .OrderByDescending(s => s.SaleDate).ToListAsync();

        public async Task<Sale> CreateAsync(Sale sale) { _ctx.Sales.Add(sale); await _ctx.SaveChangesAsync(); return sale; }
        public async Task UpdateAsync(Sale sale) { _ctx.Sales.Update(sale); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var s = await _ctx.Sales.FindAsync(id); if (s != null) { s.Status = SaleStatus.Cancelled; await _ctx.SaveChangesAsync(); } }

        public async Task<string> GenerateInvoiceNumberAsync()
        {
            var today = DateTime.Now;
            var prefix = $"INV{today:yyyyMM}";
            var last = await _ctx.Sales.Where(s => s.InvoiceNumber.StartsWith(prefix)).OrderByDescending(s => s.Id).FirstOrDefaultAsync();
            var num = last == null ? 1 : int.Parse(last.InvoiceNumber.Replace(prefix, "")) + 1;
            return $"{prefix}{num:D4}";
        }

        public async Task<decimal> GetTodaySalesAsync() =>
            await _ctx.Sales.Where(s => s.SaleDate.Date == DateTime.Today && s.Status == SaleStatus.Completed)
                .SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

        public async Task<decimal> GetMonthSalesAsync() =>
            await _ctx.Sales.Where(s => s.SaleDate.Month == DateTime.Now.Month && s.SaleDate.Year == DateTime.Now.Year && s.Status == SaleStatus.Completed)
                .SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
    }

    public class StockRepository : IStockRepository
    {
        private readonly ApplicationDbContext _ctx;
        public StockRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<StockTransaction>> GetAllAsync() =>
            await _ctx.StockTransactions.Include(s => s.Product).OrderByDescending(s => s.CreatedDate).Take(500).ToListAsync();
        public async Task<IEnumerable<StockTransaction>> GetByProductAsync(int productId) =>
            await _ctx.StockTransactions.Where(s => s.ProductId == productId).OrderByDescending(s => s.CreatedDate).ToListAsync();
        public async Task<IEnumerable<StockTransaction>> GetByDateRangeAsync(DateTime from, DateTime to) =>
            await _ctx.StockTransactions.Include(s => s.Product)
                .Where(s => s.CreatedDate.Date >= from.Date && s.CreatedDate.Date <= to.Date).ToListAsync();
        public async Task<StockTransaction> CreateAsync(StockTransaction t) { _ctx.StockTransactions.Add(t); await _ctx.SaveChangesAsync(); return t; }
    }

    public class PaymentRepository : IPaymentRepository
    {
        private readonly ApplicationDbContext _ctx;
        public PaymentRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<Payment>> GetAllAsync() => await _ctx.Payments.OrderByDescending(p => p.PaymentDate).ToListAsync();
        public async Task<Payment> CreateAsync(Payment p) { _ctx.Payments.Add(p); await _ctx.SaveChangesAsync(); return p; }
        public async Task<IEnumerable<Payment>> GetBySaleAsync(int saleId) => await _ctx.Payments.Where(p => p.SaleId == saleId).ToListAsync();
    }

    public class ExpenseRepository : IExpenseRepository
    {
        private readonly ApplicationDbContext _ctx;
        public ExpenseRepository(ApplicationDbContext ctx) => _ctx = ctx;
        public async Task<IEnumerable<Expense>> GetAllAsync() => await _ctx.Expenses.OrderByDescending(e => e.ExpenseDate).ToListAsync();
        public async Task<Expense?> GetByIdAsync(int id) => await _ctx.Expenses.FindAsync(id);
        public async Task<Expense> CreateAsync(Expense e) { _ctx.Expenses.Add(e); await _ctx.SaveChangesAsync(); return e; }
        public async Task UpdateAsync(Expense e) { _ctx.Expenses.Update(e); await _ctx.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var e = await _ctx.Expenses.FindAsync(id); if (e != null) { _ctx.Expenses.Remove(e); await _ctx.SaveChangesAsync(); } }
        public async Task<IEnumerable<Expense>> GetByDateRangeAsync(DateTime from, DateTime to) =>
            await _ctx.Expenses.Where(e => e.ExpenseDate.Date >= from.Date && e.ExpenseDate.Date <= to.Date).ToListAsync();
    }
}
