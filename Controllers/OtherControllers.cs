using AgriShop.Models;
using AgriShop.Repositories;
using AgriShop.Services;
using AgriShop.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AgriShop.Controllers
{
    // ─── Suppliers ───────────────────────────────────────────
    [Authorize(Roles = "Admin,Manager")]
    public class SuppliersController : Controller
    {
        private readonly ISupplierRepository _repo;
        public SuppliersController(ISupplierRepository repo) => _repo = repo;

        public async Task<IActionResult> Index() => View(await _repo.GetAllAsync());

        [HttpGet] public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Supplier model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.CreateAsync(model);
            TempData["Success"] = "Supplier added.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _repo.GetByIdAsync(id);
            if (s == null) return NotFound();
            return View(s);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Supplier model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.UpdateAsync(model);
            TempData["Success"] = "Supplier updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.DeleteAsync(id);
            TempData["Success"] = "Supplier deleted.";
            return RedirectToAction(nameof(Index));
        }
    }

    // ─── Customers ───────────────────────────────────────────
    [Authorize]
    public class CustomersController : Controller
    {
        private readonly ICustomerRepository _repo;
        public CustomersController(ICustomerRepository repo) => _repo = repo;

        public async Task<IActionResult> Index() => View(await _repo.GetAllAsync());

        [HttpGet] public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.CreateAsync(model);
            TempData["Success"] = "Customer added.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var c = await _repo.GetByIdAsync(id);
            if (c == null) return NotFound();
            return View(c);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.UpdateAsync(model);
            TempData["Success"] = "Customer updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.DeleteAsync(id);
            TempData["Success"] = "Customer deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> History(int id)
        {
            var customer = await _repo.GetByIdAsync(id);
            if (customer == null) return NotFound();
            var history = await _repo.GetPurchaseHistoryAsync(id);
            ViewBag.Customer = customer;
            return View(history);
        }
    }

    // ─── Purchases ───────────────────────────────────────────
    [Authorize(Roles = "Admin,Manager,StoreKeeper")]
    public class PurchasesController : Controller
    {
        private readonly IPurchaseService _purchaseService;
        private readonly ISupplierRepository _supplierRepo;
        private readonly ICategoryRepository _catRepo;
        private readonly IProductService _productService;
        private readonly IInvoiceService _invoiceService;

        public PurchasesController(IPurchaseService purchaseService, ISupplierRepository supplierRepo,
            ICategoryRepository catRepo, IProductService productService, IInvoiceService invoiceService)
        {
            _purchaseService = purchaseService;
            _supplierRepo = supplierRepo;
            _catRepo = catRepo;
            _productService = productService;
            _invoiceService = invoiceService;
        }

        public async Task<IActionResult> Index() => View(await _purchaseService.GetAllAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Suppliers = new SelectList(await _supplierRepo.GetAllAsync(), "Id", "Name");
            ViewBag.Products = await _productService.GetAllAsync();
            return View(new PurchaseViewModel { PurchaseDate = DateTime.Now });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PurchaseViewModel vm)
        {
            try
            {
                if (vm.Items == null || !vm.Items.Any())
                    return Json(new { success = false, message = "No items in purchase." });

                var createdBy = User.Identity?.Name ?? "system";
                var purchase = await _purchaseService.CreatePurchaseAsync(vm, createdBy);
                return Json(new { success = true, message = "Purchase saved.", id = purchase.Id, number = purchase.PurchaseNumber });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var purchase = await _purchaseService.GetByIdAsync(id);
            if (purchase == null) return NotFound();
            return View(purchase);
        }
    }

    // ─── Sales ───────────────────────────────────────────────
    [Authorize]
    public class SalesController : Controller
    {
        private readonly ISaleService _saleService;
        private readonly ICustomerRepository _customerRepo;
        private readonly IProductService _productService;
        private readonly IInvoiceService _invoiceService;

        public SalesController(ISaleService saleService, ICustomerRepository customerRepo,
            IProductService productService, IInvoiceService invoiceService)
        {
            _saleService = saleService;
            _customerRepo = customerRepo;
            _productService = productService;
            _invoiceService = invoiceService;
        }

        public async Task<IActionResult> Index() => View(await _saleService.GetAllAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Customers = new SelectList(await _customerRepo.GetAllAsync(), "Id", "Name");
            return View(new SaleViewModel { SaleDate = DateTime.Now });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SaleViewModel vm)
        {
            try
            {
                if (vm.Items == null || !vm.Items.Any())
                    return Json(new { success = false, message = "No items in sale." });

                var createdBy = User.Identity?.Name ?? "system";
                var sale = await _saleService.CreateSaleAsync(vm, createdBy);
                return Json(new { success = true, message = "Sale completed.", id = sale.Id, invoiceNumber = sale.InvoiceNumber, total = sale.TotalAmount, change = sale.ChangeAmount });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var sale = await _saleService.GetByIdAsync(id);
            if (sale == null) return NotFound();
            return View(sale);
        }

        [HttpGet]
        public async Task<IActionResult> PrintInvoice(int id)
        {
            var sale = await _saleService.GetByIdAsync(id);
            if (sale == null) return NotFound();
            ViewBag.ShopName = "Green Fields Agriculture Shop";
            return View(sale);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadInvoice(int id)
        {
            var bytes = await _invoiceService.GeneratePdfAsync(id);
            if (bytes.Length == 0) return NotFound();
            var sale = await _saleService.GetByIdAsync(id);
            return File(bytes, "application/pdf", $"Invoice_{sale?.InvoiceNumber}.pdf");
        }

        [HttpPost]
        public async Task<IActionResult> Return(int id, string reason)
        {
            try
            {
                await _saleService.ReturnSaleAsync(id, reason);
                TempData["Success"] = "Sale returned successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // ─── Stock ───────────────────────────────────────────────
    [Authorize(Roles = "Admin,Manager,StoreKeeper")]
    public class StockController : Controller
    {
        private readonly IStockService _stockService;
        private readonly IProductService _productService;

        public StockController(IStockService stockService, IProductService productService)
        { _stockService = stockService; _productService = productService; }

        public async Task<IActionResult> Index()
        {
            var history = await _stockService.GetHistoryAsync();
            return View(history);
        }

        [HttpGet]
        public async Task<IActionResult> ProductHistory(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);
            if (product == null) return NotFound();
            var history = await _stockService.GetHistoryAsync(productId);
            ViewBag.Product = product;
            return View(history);
        }

        [HttpGet]
        public async Task<IActionResult> Adjust()
        {
            ViewBag.Products = new SelectList(await _productService.GetAllAsync(), "Id", "Name");
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Adjust(int productId, int quantity, string remarks)
        {
            try
            {
                var createdBy = User.Identity?.Name ?? "system";
                await _stockService.AdjustStockAsync(productId, quantity, remarks, createdBy);
                TempData["Success"] = "Stock adjusted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                ViewBag.Products = new SelectList(await _productService.GetAllAsync(), "Id", "Name");
                return View();
            }
        }
    }

    // ─── Reports ─────────────────────────────────────────────
    [Authorize(Roles = "Admin,Manager")]
    public class ReportsController : Controller
    {
        private readonly IReportService _reportService;
        private readonly IInvoiceService _invoiceService;
        private readonly ICategoryRepository _catRepo;
        private readonly IProductService _productService;
        private readonly ICustomerRepository _customerRepo;
        private readonly ISupplierRepository _supplierRepo;
        private readonly IExpenseRepository _expenseRepo;

        public ReportsController(IReportService reportService, IInvoiceService invoiceService,
            ICategoryRepository catRepo, IProductService productService,
            ICustomerRepository customerRepo, ISupplierRepository supplierRepo,
            IExpenseRepository expenseRepo)
        {
            _reportService = reportService; _invoiceService = invoiceService;
            _catRepo = catRepo; _productService = productService;
            _customerRepo = customerRepo; _supplierRepo = supplierRepo;
            _expenseRepo = expenseRepo;
        }

        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> Sales(ReportFilterViewModel? filter)
        {
            filter ??= new ReportFilterViewModel();
            var vm = await _reportService.GetSalesReportAsync(filter);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportSalesExcel(DateTime fromDate, DateTime toDate)
        {
            var bytes = await _invoiceService.ExportSalesExcelAsync(fromDate, toDate);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Sales_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> Purchases(ReportFilterViewModel? filter)
        {
            filter ??= new ReportFilterViewModel();
            var vm = await _reportService.GetPurchaseReportAsync(filter);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportPurchaseExcel(DateTime fromDate, DateTime toDate)
        {
            var bytes = await _invoiceService.ExportPurchaseExcelAsync(fromDate, toDate);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Purchases_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ProfitLoss(ReportFilterViewModel? filter)
        {
            filter ??= new ReportFilterViewModel();
            var vm = await _reportService.GetProfitLossAsync(filter);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Stock()
        {
            var vm = await _reportService.GetStockReportAsync();
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> DailySales()
        {
            var filter = new ReportFilterViewModel { FromDate = DateTime.Today, ToDate = DateTime.Today };
            var vm = await _reportService.GetSalesReportAsync(filter);
            return View(vm);
        }

        // ─── Expenses ─────────────────────────────────────────
        public async Task<IActionResult> Expenses()
        {
            var expenses = await _expenseRepo.GetAllAsync();
            return View(expenses);
        }

        [HttpGet]
        public IActionResult CreateExpense() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateExpense(Expense model)
        {
            if (!ModelState.IsValid) return View(model);
            model.CreatedBy = User.Identity?.Name;
            await _expenseRepo.CreateAsync(model);
            TempData["Success"] = "Expense recorded.";
            return RedirectToAction(nameof(Expenses));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteExpense(int id)
        {
            await _expenseRepo.DeleteAsync(id);
            TempData["Success"] = "Expense deleted.";
            return RedirectToAction(nameof(Expenses));
        }
    }
}
