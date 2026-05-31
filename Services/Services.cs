using AgriShop.Data;
using AgriShop.Models;
using AgriShop.Repositories;
using AgriShop.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Drawing;
using System.Drawing.Imaging;

namespace AgriShop.Services
{
    // ─── Interfaces ─────────────────────────────────────────
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllAsync();
        Task<Product?> GetByIdAsync(int id);
        Task<Product?> GetByBarcodeAsync(string barcode);
        Task<IEnumerable<Product>> SearchAsync(string term);
        Task<IEnumerable<Product>> GetLowStockAsync();
        Task<IEnumerable<Product>> GetExpiringAsync(int days = 30);
        Task<Product> CreateAsync(ProductViewModel vm, string? imagePath);
        Task UpdateAsync(int id, ProductViewModel vm, string? imagePath);
        Task DeleteAsync(int id);
    }

    public interface IPurchaseService
    {
        Task<Purchase> CreatePurchaseAsync(PurchaseViewModel vm, string createdBy);
        Task<IEnumerable<Purchase>> GetAllAsync();
        Task<Purchase?> GetByIdAsync(int id);
    }

    public interface ISaleService
    {
        Task<Sale> CreateSaleAsync(SaleViewModel vm, string createdBy);
        Task<IEnumerable<Sale>> GetAllAsync();
        Task<Sale?> GetByIdAsync(int id);
        Task<decimal> GetTodaySalesAsync();
        Task ReturnSaleAsync(int saleId, string reason);
    }

    public interface IReportService
    {
        Task<DashboardViewModel> GetDashboardDataAsync();
        Task<SalesReportViewModel> GetSalesReportAsync(ReportFilterViewModel filter);
        Task<PurchaseReportViewModel> GetPurchaseReportAsync(ReportFilterViewModel filter);
        Task<ProfitLossViewModel> GetProfitLossAsync(ReportFilterViewModel filter);
        Task<StockReportViewModel> GetStockReportAsync();
    }

    public interface IStockService
    {
        Task<IEnumerable<StockTransaction>> GetHistoryAsync(int? productId = null);
        Task AdjustStockAsync(int productId, int qty, string reason, string createdBy);
    }

    public interface IBarcodeService
    {
        string GenerateBarcode(string code);
        string GenerateSKU(string productName, int categoryId);
    }

    public interface IInvoiceService
    {
        Task<byte[]> GeneratePdfAsync(int saleId);
        Task<byte[]> ExportSalesExcelAsync(DateTime from, DateTime to);
        Task<byte[]> ExportPurchaseExcelAsync(DateTime from, DateTime to);
    }

    // ─── Implementations ─────────────────────────────────────

    public class ProductService : IProductService
    {
        private readonly IProductRepository _repo;
        public ProductService(IProductRepository repo) => _repo = repo;

        public Task<IEnumerable<Product>> GetAllAsync() => _repo.GetAllAsync();
        public Task<Product?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);
        public Task<Product?> GetByBarcodeAsync(string barcode) => _repo.GetByBarcodeAsync(barcode);
        public Task<IEnumerable<Product>> SearchAsync(string term) => _repo.SearchAsync(term);
        public Task<IEnumerable<Product>> GetLowStockAsync() => _repo.GetLowStockAsync();
        public Task<IEnumerable<Product>> GetExpiringAsync(int days = 30) => _repo.GetExpiringAsync(days);

        public async Task<Product> CreateAsync(ProductViewModel vm, string? imagePath)
        {
            var product = new Product
            {
                Name = vm.Name, Description = vm.Description, SKU = vm.SKU,
                Barcode = vm.Barcode, BatchNumber = vm.BatchNumber,
                CategoryId = vm.CategoryId, CompanyId = vm.CompanyId,
                PurchasePrice = vm.PurchasePrice, SalePrice = vm.SalePrice, MRP = vm.MRP,
                GSTRate = vm.GSTRate, CurrentStock = vm.CurrentStock,
                MinStockLevel = vm.MinStockLevel, Unit = vm.Unit,
                ExpiryDate = vm.ExpiryDate, ImagePath = imagePath
            };
            return await _repo.CreateAsync(product);
        }

        public async Task UpdateAsync(int id, ProductViewModel vm, string? imagePath)
        {
            var product = await _repo.GetByIdAsync(id) ?? throw new Exception("Product not found");
            product.Name = vm.Name; product.Description = vm.Description;
            product.SKU = vm.SKU; product.Barcode = vm.Barcode; product.BatchNumber = vm.BatchNumber;
            product.CategoryId = vm.CategoryId; product.CompanyId = vm.CompanyId;
            product.PurchasePrice = vm.PurchasePrice; product.SalePrice = vm.SalePrice; product.MRP = vm.MRP;
            product.GSTRate = vm.GSTRate; product.MinStockLevel = vm.MinStockLevel;
            product.Unit = vm.Unit; product.ExpiryDate = vm.ExpiryDate;
            if (imagePath != null) product.ImagePath = imagePath;
            await _repo.UpdateAsync(product);
        }

        public Task DeleteAsync(int id) => _repo.DeleteAsync(id);
    }

    public class PurchaseService : IPurchaseService
    {
        private readonly IPurchaseRepository _purchRepo;
        private readonly IProductRepository _prodRepo;
        private readonly IStockRepository _stockRepo;
        private readonly ApplicationDbContext _ctx;

        public PurchaseService(IPurchaseRepository purchRepo, IProductRepository prodRepo, IStockRepository stockRepo, ApplicationDbContext ctx)
        {
            _purchRepo = purchRepo; _prodRepo = prodRepo; _stockRepo = stockRepo; _ctx = ctx;
        }

        public async Task<Purchase> CreatePurchaseAsync(PurchaseViewModel vm, string createdBy)
        {
            var purchase = new Purchase
            {
                PurchaseNumber = await _purchRepo.GeneratePurchaseNumberAsync(),
                SupplierId = vm.SupplierId,
                PurchaseDate = vm.PurchaseDate,
                InvoiceNumber = vm.InvoiceNumber,
                PaymentMethod = vm.PaymentMethod,
                Notes = vm.Notes,
                CreatedBy = createdBy
            };

            decimal subTotal = 0, taxTotal = 0, discTotal = 0;
            foreach (var item in vm.Items)
            {
                var product = await _prodRepo.GetByIdAsync(item.ProductId) ?? throw new Exception($"Product {item.ProductId} not found");
                decimal baseAmt = item.Quantity * item.PurchasePrice;
                decimal disc = baseAmt * item.DiscountPercent / 100;
                decimal taxable = baseAmt - disc;
                decimal gst = taxable * item.GSTRate / 100;
                decimal total = taxable + gst;

                subTotal += taxable;
                taxTotal += gst;
                discTotal += disc;

                purchase.PurchaseDetails.Add(new PurchaseDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Unit = item.Unit ?? product.Unit,
                    PurchasePrice = item.PurchasePrice,
                    MRP = item.MRP > 0 ? item.MRP : product.MRP,
                    DiscountPercent = item.DiscountPercent,
                    DiscountAmount = disc,
                    GSTRate = item.GSTRate,
                    GSTAmount = gst,
                    TotalPrice = total,
                    BatchNumber = item.BatchNumber,
                    ExpiryDate = item.ExpiryDate
                });
            }

            purchase.SubTotal = subTotal;
            purchase.TaxAmount = taxTotal;
            purchase.DiscountAmount = discTotal + vm.DiscountAmount;
            purchase.TotalAmount = subTotal + taxTotal - vm.DiscountAmount;
            purchase.PaidAmount = vm.PaidAmount;
            purchase.DueAmount = purchase.TotalAmount - vm.PaidAmount;

            var saved = await _purchRepo.CreateAsync(purchase);

            // Update stock
            foreach (var item in vm.Items)
            {
                var prod = await _prodRepo.GetByIdAsync(item.ProductId);
                int qty = (int)item.Quantity;
                await _prodRepo.UpdateStockAsync(item.ProductId, qty);
                if (item.BatchNumber != null && prod != null)
                {
                    prod.BatchNumber = item.BatchNumber;
                    if (item.ExpiryDate != null) prod.ExpiryDate = item.ExpiryDate;
                    await _prodRepo.UpdateAsync(prod);
                }
                await _stockRepo.CreateAsync(new StockTransaction
                {
                    ProductId = item.ProductId,
                    TransactionType = TransactionType.Purchase,
                    Quantity = item.Quantity,
                    BalanceAfter = (prod?.CurrentStock ?? 0),
                    ReferenceNumber = saved.PurchaseNumber,
                    Remarks = $"Purchase from supplier #{vm.SupplierId}",
                    CreatedBy = createdBy
                });
            }

            return saved;
        }

        public Task<IEnumerable<Purchase>> GetAllAsync() => _purchRepo.GetAllAsync();
        public Task<Purchase?> GetByIdAsync(int id) => _purchRepo.GetByIdAsync(id);
    }

    public class SaleService : ISaleService
    {
        private readonly ISaleRepository _saleRepo;
        private readonly IProductRepository _prodRepo;
        private readonly IStockRepository _stockRepo;
        private readonly IPaymentRepository _payRepo;
        private readonly ApplicationDbContext _ctx;

        public SaleService(ISaleRepository saleRepo, IProductRepository prodRepo, IStockRepository stockRepo, IPaymentRepository payRepo, ApplicationDbContext ctx)
        {
            _saleRepo = saleRepo; _prodRepo = prodRepo; _stockRepo = stockRepo; _payRepo = payRepo; _ctx = ctx;
        }

        public async Task<Sale> CreateSaleAsync(SaleViewModel vm, string createdBy)
        {
            var sale = new Sale
            {
                InvoiceNumber = await _saleRepo.GenerateInvoiceNumberAsync(),
                CustomerId = vm.CustomerId == 0 ? null : vm.CustomerId,
                SaleDate = vm.SaleDate,
                PaymentMethod = vm.PaymentMethod,
                Notes = vm.Notes,
                CreatedBy = createdBy
            };

            decimal subTotal = 0, taxTotal = 0, discTotal = 0;
            foreach (var item in vm.Items)
            {
                var product = await _prodRepo.GetByIdAsync(item.ProductId) ?? throw new Exception($"Product {item.ProductId} not found");
                if (product.CurrentStock < item.Quantity)
                    throw new Exception($"Insufficient stock for {product.Name}. Available: {product.CurrentStock}");

                decimal baseAmt = item.Quantity * item.SalePrice;
                decimal disc = baseAmt * item.DiscountPercent / 100;
                decimal taxable = baseAmt - disc;
                decimal gst = taxable * item.GSTRate / 100;
                decimal total = taxable + gst;

                subTotal += taxable;
                taxTotal += gst;
                discTotal += disc;

                sale.SaleDetails.Add(new SaleDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Unit = item.Unit ?? product.Unit,
                    SalePrice = item.SalePrice,
                    MRP = item.MRP > 0 ? item.MRP : product.MRP,
                    DiscountPercent = item.DiscountPercent,
                    DiscountAmount = disc,
                    GSTRate = item.GSTRate,
                    GSTAmount = gst,
                    TotalPrice = total
                });
            }

            decimal billDiscount = vm.DiscountPercent > 0 ? subTotal * vm.DiscountPercent / 100 : vm.DiscountAmount;
            sale.SubTotal = subTotal;
            sale.TaxAmount = taxTotal;
            sale.DiscountAmount = discTotal + billDiscount;
            sale.DiscountPercent = vm.DiscountPercent;
            sale.TotalAmount = subTotal + taxTotal - billDiscount;
            sale.PaidAmount = vm.PaidAmount;
            sale.DueAmount = Math.Max(0, sale.TotalAmount - vm.PaidAmount);
            sale.ChangeAmount = Math.Max(0, vm.PaidAmount - sale.TotalAmount);

            var saved = await _saleRepo.CreateAsync(sale);

            // Deduct stock
            foreach (var item in vm.Items)
            {
                var prod = await _prodRepo.GetByIdAsync(item.ProductId);
                await _prodRepo.UpdateStockAsync(item.ProductId, -(int)item.Quantity);
                await _stockRepo.CreateAsync(new StockTransaction
                {
                    ProductId = item.ProductId,
                    TransactionType = TransactionType.Sale,
                    Quantity = -item.Quantity,
                    BalanceAfter = (prod?.CurrentStock ?? 0) - (int)item.Quantity,
                    ReferenceNumber = saved.InvoiceNumber,
                    Remarks = $"Sale Invoice #{saved.InvoiceNumber}",
                    CreatedBy = createdBy
                });
            }

            // Payment record
            if (vm.PaidAmount > 0)
                await _payRepo.CreateAsync(new Payment
                {
                    SaleId = saved.Id,
                    CustomerId = sale.CustomerId,
                    Amount = vm.PaidAmount,
                    PaymentMethod = vm.PaymentMethod,
                    PaymentDate = DateTime.Now,
                    CreatedBy = createdBy
                });

            return saved;
        }

        public Task<IEnumerable<Sale>> GetAllAsync() => _saleRepo.GetAllAsync();
        public Task<Sale?> GetByIdAsync(int id) => _saleRepo.GetByIdAsync(id);
        public Task<decimal> GetTodaySalesAsync() => _saleRepo.GetTodaySalesAsync();

        public async Task ReturnSaleAsync(int saleId, string reason)
        {
            var sale = await _saleRepo.GetByIdAsync(saleId) ?? throw new Exception("Sale not found");
            sale.Status = SaleStatus.Returned;
            await _saleRepo.UpdateAsync(sale);
            foreach (var item in sale.SaleDetails)
            {
                await _prodRepo.UpdateStockAsync(item.ProductId, (int)item.Quantity);
                await _stockRepo.CreateAsync(new StockTransaction
                {
                    ProductId = item.ProductId,
                    TransactionType = TransactionType.Return,
                    Quantity = item.Quantity,
                    BalanceAfter = 0,
                    ReferenceNumber = sale.InvoiceNumber,
                    Remarks = $"Return: {reason}"
                });
            }
        }
    }

    public class ReportService : IReportService
    {
        private readonly ApplicationDbContext _ctx;

        public ReportService(ApplicationDbContext ctx)
        {
            _ctx = ctx;
        }

        public async Task<DashboardViewModel> GetDashboardDataAsync()
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var todaySales = await _ctx.Sales.Where(s => s.SaleDate.Date == today && s.Status == SaleStatus.Completed).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
            var monthSales = await _ctx.Sales.Where(s => s.SaleDate >= monthStart && s.Status == SaleStatus.Completed).SumAsync(s => (decimal?)s.TotalAmount) ?? 0;
            var todayPurchase = await _ctx.Purchases.Where(p => p.PurchaseDate.Date == today).SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

            var todayCost = await _ctx.SaleDetails
                .Include(sd => sd.Sale)
                .Include(sd => sd.Product)
                .Where(sd => sd.Sale != null && sd.Sale.SaleDate.Date == today && sd.Sale.Status == SaleStatus.Completed)
                .SumAsync(sd => (decimal?)(sd.Quantity * (sd.Product != null ? sd.Product.PurchasePrice : 0))) ?? 0;

            var weeklySales = await _ctx.Sales
                .Where(s => s.SaleDate.Date >= today.AddDays(-6) && s.Status == SaleStatus.Completed)
                .GroupBy(s => s.SaleDate.Date)
                .Select(g => new SaleChartData { Date = g.Key.ToString("dd/MM"), Amount = g.Sum(s => s.TotalAmount) })
                .ToListAsync();

            var catStock = await _ctx.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive)
                .GroupBy(p => p.Category != null ? p.Category.Name : "Unknown")
                .Select(g => new CategoryStockData { Category = g.Key ?? "Unknown", Count = g.Sum(p => p.CurrentStock) })
                .ToListAsync();

            return new DashboardViewModel
            {
                TodaySales = todaySales,
                MonthSales = monthSales,
                TodayPurchase = todayPurchase,
                TotalProducts = await _ctx.Products.CountAsync(p => p.IsActive),
                LowStockCount = await _ctx.Products.CountAsync(p => p.IsActive && p.CurrentStock <= p.MinStockLevel),
                ExpiringCount = await _ctx.Products.CountAsync(p => p.IsActive && p.ExpiryDate != null && p.ExpiryDate <= DateTime.Now.AddDays(30)),
                TotalCustomers = await _ctx.Customers.CountAsync(c => c.IsActive),
                TotalSuppliers = await _ctx.Suppliers.CountAsync(s => s.IsActive),
                TodayProfit = todaySales - todayCost,
                MonthProfit = monthSales * 0.2m,
                WeeklySales = weeklySales,
                CategoryStock = catStock,
                RecentSales = await _ctx.Sales.Include(s => s.Customer).Where(s => s.Status == SaleStatus.Completed).OrderByDescending(s => s.SaleDate).Take(5).ToListAsync(),
                LowStockProducts = await _ctx.Products.Include(p => p.Category).Where(p => p.IsActive && p.CurrentStock <= p.MinStockLevel).Take(5).ToListAsync(),
                ExpiringProducts = await _ctx.Products.Include(p => p.Category).Where(p => p.IsActive && p.ExpiryDate != null && p.ExpiryDate <= DateTime.Now.AddDays(30)).Take(5).ToListAsync()
            };
        }

        public async Task<SalesReportViewModel> GetSalesReportAsync(ReportFilterViewModel filter)
        {
            var sales = await _ctx.Sales
                .Include(s => s.Customer)
                .Include(s => s.SaleDetails).ThenInclude(sd => sd.Product)
                .Where(s => s.SaleDate.Date >= filter.FromDate.Date && s.SaleDate.Date <= filter.ToDate.Date && s.Status == SaleStatus.Completed)
                .OrderByDescending(s => s.SaleDate).ToListAsync();

            return new SalesReportViewModel
            {
                Filter = filter,
                Sales = sales,
                TotalAmount = sales.Sum(s => s.TotalAmount),
                TotalTax = sales.Sum(s => s.TaxAmount),
                TotalDiscount = sales.Sum(s => s.DiscountAmount),
                TotalInvoices = sales.Count
            };
        }

        public async Task<PurchaseReportViewModel> GetPurchaseReportAsync(ReportFilterViewModel filter)
        {
            var purchases = await _ctx.Purchases
                .Include(p => p.Supplier)
                .Include(p => p.PurchaseDetails).ThenInclude(pd => pd.Product)
                .Where(p => p.PurchaseDate.Date >= filter.FromDate.Date && p.PurchaseDate.Date <= filter.ToDate.Date)
                .OrderByDescending(p => p.PurchaseDate).ToListAsync();

            return new PurchaseReportViewModel
            {
                Filter = filter,
                Purchases = purchases,
                TotalAmount = purchases.Sum(p => p.TotalAmount),
                TotalTax = purchases.Sum(p => p.TaxAmount),
                TotalDiscount = purchases.Sum(p => p.DiscountAmount),
                TotalOrders = purchases.Count
            };
        }

        public async Task<ProfitLossViewModel> GetProfitLossAsync(ReportFilterViewModel filter)
        {
            var totalSales = await _ctx.Sales
                .Where(s => s.SaleDate.Date >= filter.FromDate.Date && s.SaleDate.Date <= filter.ToDate.Date && s.Status == SaleStatus.Completed)
                .SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

            var totalPurchases = await _ctx.Purchases
                .Where(p => p.PurchaseDate.Date >= filter.FromDate.Date && p.PurchaseDate.Date <= filter.ToDate.Date)
                .SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

            var totalExpenses = await _ctx.Expenses
                .Where(e => e.ExpenseDate.Date >= filter.FromDate.Date && e.ExpenseDate.Date <= filter.ToDate.Date)
                .SumAsync(e => (decimal?)e.Amount) ?? 0;

            var productProfit = await _ctx.SaleDetails
                .Include(sd => sd.Product)
                .Include(sd => sd.Sale)
                .Where(sd => sd.Sale != null &&
                             sd.Sale.SaleDate.Date >= filter.FromDate.Date &&
                             sd.Sale.SaleDate.Date <= filter.ToDate.Date &&
                             sd.Sale.Status == SaleStatus.Completed)
                .GroupBy(sd => sd.Product != null ? sd.Product.Name : "Unknown")
                .Select(g => new ProductProfitItem
                {
                    ProductName = g.Key ?? "",
                    QuantitySold = g.Sum(sd => sd.Quantity),
                    Revenue = g.Sum(sd => sd.TotalPrice),
                    Cost = g.Sum(sd => sd.Quantity * (sd.Product != null ? sd.Product.PurchasePrice : 0)),
                    Profit = g.Sum(sd => sd.TotalPrice) - g.Sum(sd => sd.Quantity * (sd.Product != null ? sd.Product.PurchasePrice : 0))
                }).ToListAsync();

            var gross = totalSales - totalPurchases;
            var net = gross - totalExpenses;

            return new ProfitLossViewModel
            {
                Filter = filter,
                TotalSales = totalSales,
                TotalPurchases = totalPurchases,
                TotalExpenses = totalExpenses,
                GrossProfit = gross,
                NetProfit = net,
                ProfitPercent = totalSales > 0 ? Math.Round(net / totalSales * 100, 2) : 0,
                ProductWiseProfit = productProfit.OrderByDescending(p => p.Profit).Take(20).ToList()
            };
        }

        public async Task<StockReportViewModel> GetStockReportAsync()
        {
            var products = await _ctx.Products.Include(p => p.Category).Include(p => p.Company).Where(p => p.IsActive).ToListAsync();
            return new StockReportViewModel
            {
                Products = products,
                TotalProducts = products.Count,
                LowStockCount = products.Count(p => p.CurrentStock <= p.MinStockLevel && p.CurrentStock > 0),
                OutOfStockCount = products.Count(p => p.CurrentStock == 0),
                ExpiringCount = products.Count(p => p.ExpiryDate != null && p.ExpiryDate <= DateTime.Now.AddDays(30))
            };
        }
    }

    public class StockService : IStockService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IProductRepository _prodRepo;

        public StockService(IStockRepository stockRepo, IProductRepository prodRepo)
        { _stockRepo = stockRepo; _prodRepo = prodRepo; }

        public Task<IEnumerable<StockTransaction>> GetHistoryAsync(int? productId = null) =>
            productId.HasValue ? _stockRepo.GetByProductAsync(productId.Value) : _stockRepo.GetAllAsync();

        public async Task AdjustStockAsync(int productId, int qty, string reason, string createdBy)
        {
            var prod = await _prodRepo.GetByIdAsync(productId) ?? throw new Exception("Product not found");
            await _prodRepo.UpdateStockAsync(productId, qty);
            await _stockRepo.CreateAsync(new StockTransaction
            {
                ProductId = productId,
                TransactionType = TransactionType.Adjustment,
                Quantity = qty,
                BalanceAfter = prod.CurrentStock + qty,
                Remarks = reason,
                CreatedBy = createdBy
            });
        }
    }

    public class BarcodeService : IBarcodeService
    {
        public string GenerateBarcode(string code)
        {
            try
            {
                //var b = new BarcodeLib.Barcode
                //{
                //    IncludeLabel = true,
                //    Width = 300,
                //    Height = 100
                //};
                //var img = b.Encode(BarcodeLib.TYPE.CODE128, code,
                //    System.Drawing.Color.Black,
                //    System.Drawing.Color.White);
                //using var ms = new MemoryStream();
                //img.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                //return Convert.ToBase64String(ms.ToArray());
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public string GenerateSKU(string productName, int categoryId)
        {
            var prefix = new string(productName
                .Where(char.IsLetter).Take(4).ToArray()).ToUpper();
            if (string.IsNullOrEmpty(prefix)) prefix = "PROD";
            return $"{prefix}{categoryId:D2}{DateTime.Now.Ticks % 10000:D4}";
        }
    }

    public class InvoiceService : IInvoiceService
    {
        private readonly ApplicationDbContext _ctx;
        private readonly IConfiguration _config;

        public InvoiceService(ApplicationDbContext ctx, IConfiguration config)
        { _ctx = ctx; _config = config; }

        public async Task<byte[]> GeneratePdfAsync(int saleId)
        {
            var sale = await _ctx.Sales
                .Include(s => s.Customer)
                .Include(s => s.SaleDetails).ThenInclude(sd => sd.Product).ThenInclude(p => p!.Category)
                .FirstOrDefaultAsync(s => s.Id == saleId);
            if (sale == null) return Array.Empty<byte>();

            var shopName = _config["AppSettings:ShopName"] ?? "AgriShop";
            var gst = _config["AppSettings:GSTNumber"] ?? "";
            var addr = _config["AppSettings:Address"] ?? "";
            var phone = _config["AppSettings:Phone"] ?? "";

            using var ms = new MemoryStream();
            var writer = new iText.Kernel.Pdf.PdfWriter(ms);
            var pdf = new iText.Kernel.Pdf.PdfDocument(writer);
            var doc = new iText.Layout.Document(pdf, iText.Kernel.Geom.PageSize.A4);

            var bold = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);
            var regular = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA);

            doc.Add(new iText.Layout.Element.Paragraph(shopName).SetFont(bold).SetFontSize(18).SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER));
            doc.Add(new iText.Layout.Element.Paragraph(addr).SetFont(regular).SetFontSize(10).SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER));
            doc.Add(new iText.Layout.Element.Paragraph($"GST: {gst} | Phone: {phone}").SetFont(regular).SetFontSize(10).SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER));
            doc.Add(new iText.Layout.Element.Paragraph("─────────────────────────────────────────────────────").SetFont(regular).SetFontSize(10));
            doc.Add(new iText.Layout.Element.Paragraph($"Invoice: {sale.InvoiceNumber}    Date: {sale.SaleDate:dd/MM/yyyy HH:mm}").SetFont(bold).SetFontSize(11));
            doc.Add(new iText.Layout.Element.Paragraph($"Customer: {sale.Customer?.Name ?? "Walk-in"}    Payment: {sale.PaymentMethod}").SetFont(regular).SetFontSize(10));
            doc.Add(new iText.Layout.Element.Paragraph(" "));

            var table = new iText.Layout.Element.Table(new float[] { 30, 150, 40, 70, 50, 70 }).SetWidth(iText.Layout.Properties.UnitValue.CreatePercentValue(100));
            foreach (var h in new[] { "#", "Product", "Qty", "Rate", "GST%", "Amount" })
                table.AddHeaderCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(h).SetFont(bold).SetFontSize(9)));

            int sr = 1;
            foreach (var item in sale.SaleDetails)
            {
                table.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(sr++.ToString()).SetFont(regular).SetFontSize(9)));
                table.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(item.Product?.Name ?? "").SetFont(regular).SetFontSize(9)));
                table.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(item.Quantity.ToString("F2")).SetFont(regular).SetFontSize(9)));
                table.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(item.SalePrice.ToString("F2")).SetFont(regular).SetFontSize(9)));
                table.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph($"{item.GSTRate}%").SetFont(regular).SetFontSize(9)));
                table.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(item.TotalPrice.ToString("F2")).SetFont(regular).SetFontSize(9)));
            }
            doc.Add(table);

            doc.Add(new iText.Layout.Element.Paragraph(" "));
            doc.Add(new iText.Layout.Element.Paragraph($"Sub Total: ₹{sale.SubTotal:F2}").SetFont(regular).SetFontSize(10).SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT));
            doc.Add(new iText.Layout.Element.Paragraph($"Discount: ₹{sale.DiscountAmount:F2}").SetFont(regular).SetFontSize(10).SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT));
            doc.Add(new iText.Layout.Element.Paragraph($"GST: ₹{sale.TaxAmount:F2}").SetFont(regular).SetFontSize(10).SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT));
            doc.Add(new iText.Layout.Element.Paragraph($"TOTAL: ₹{sale.TotalAmount:F2}").SetFont(bold).SetFontSize(13).SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT));
            doc.Add(new iText.Layout.Element.Paragraph($"Paid: ₹{sale.PaidAmount:F2}  Due: ₹{sale.DueAmount:F2}").SetFont(regular).SetFontSize(10).SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT));
            doc.Add(new iText.Layout.Element.Paragraph(" "));
            doc.Add(new iText.Layout.Element.Paragraph("Thank you for your purchase!").SetFont(bold).SetFontSize(11).SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER));

            doc.Close();
            return ms.ToArray();
        }

        public async Task<byte[]> ExportSalesExcelAsync(DateTime from, DateTime to)
        {
            var sales = await _ctx.Sales.Include(s => s.Customer)
                .Where(s => s.SaleDate.Date >= from.Date && s.SaleDate.Date <= to.Date && s.Status == SaleStatus.Completed)
                .OrderByDescending(s => s.SaleDate).ToListAsync();

            using var wb = new ClosedXML.Excel.XLWorkbook();
            var ws = wb.Worksheets.Add("Sales Report");
            ws.Cell(1, 1).Value = "Invoice No";
            ws.Cell(1, 2).Value = "Date";
            ws.Cell(1, 3).Value = "Customer";
            ws.Cell(1, 4).Value = "Sub Total";
            ws.Cell(1, 5).Value = "Discount";
            ws.Cell(1, 6).Value = "GST";
            ws.Cell(1, 7).Value = "Total";
            ws.Cell(1, 8).Value = "Paid";
            ws.Cell(1, 9).Value = "Due";
            ws.Cell(1, 10).Value = "Payment";
            var row = 2;
            foreach (var s in sales)
            {
                ws.Cell(row, 1).Value = s.InvoiceNumber;
                ws.Cell(row, 2).Value = s.SaleDate.ToString("dd/MM/yyyy");
                ws.Cell(row, 3).Value = s.Customer?.Name ?? "Walk-in";
                ws.Cell(row, 4).Value = s.SubTotal;
                ws.Cell(row, 5).Value = s.DiscountAmount;
                ws.Cell(row, 6).Value = s.TaxAmount;
                ws.Cell(row, 7).Value = s.TotalAmount;
                ws.Cell(row, 8).Value = s.PaidAmount;
                ws.Cell(row, 9).Value = s.DueAmount;
                ws.Cell(row, 10).Value = s.PaymentMethod.ToString();
                row++;
            }
            ws.Columns().AdjustToContents();
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        public async Task<byte[]> ExportPurchaseExcelAsync(DateTime from, DateTime to)
        {
            var purchases = await _ctx.Purchases.Include(p => p.Supplier)
                .Where(p => p.PurchaseDate.Date >= from.Date && p.PurchaseDate.Date <= to.Date)
                .OrderByDescending(p => p.PurchaseDate).ToListAsync();

            using var wb = new ClosedXML.Excel.XLWorkbook();
            var ws = wb.Worksheets.Add("Purchase Report");
            ws.Cell(1, 1).Value = "Purchase No"; ws.Cell(1, 2).Value = "Date"; ws.Cell(1, 3).Value = "Supplier";
            ws.Cell(1, 4).Value = "Total"; ws.Cell(1, 5).Value = "Paid"; ws.Cell(1, 6).Value = "Due";
            var row = 2;
            foreach (var p in purchases)
            {
                ws.Cell(row, 1).Value = p.PurchaseNumber; ws.Cell(row, 2).Value = p.PurchaseDate.ToString("dd/MM/yyyy");
                ws.Cell(row, 3).Value = p.Supplier?.Name; ws.Cell(row, 4).Value = p.TotalAmount;
                ws.Cell(row, 5).Value = p.PaidAmount; ws.Cell(row, 6).Value = p.DueAmount;
                row++;
            }
            ws.Columns().AdjustToContents();
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }
    }
}
