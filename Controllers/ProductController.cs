using AgriShop.Models;
using AgriShop.Repositories;
using AgriShop.Services;
using AgriShop.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AgriShop.Controllers
{
    [Authorize]
    public class ProductsController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryRepository _catRepo;
        private readonly ICompanyRepository _compRepo;
        private readonly IBarcodeService _barcodeService;
        private readonly IWebHostEnvironment _env;

        public ProductsController(IProductService productService, ICategoryRepository catRepo,
            ICompanyRepository compRepo, IBarcodeService barcodeService, IWebHostEnvironment env)
        {
            _productService = productService;
            _catRepo = catRepo;
            _compRepo = compRepo;
            _barcodeService = barcodeService;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllAsync();
            return View(products);
        }

        public async Task<IActionResult> LowStock()
        {
            var products = await _productService.GetLowStockAsync();
            return View(products);
        }

        public async Task<IActionResult> Expiring()
        {
            var products = await _productService.GetExpiringAsync(60);
            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            var vm = new ProductViewModel();
            vm.SKU = _barcodeService.GenerateSKU("PROD", 1);
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(vm);
            }

            string? imagePath = null;
            if (vm.ImageFile != null && vm.ImageFile.Length > 0)
                imagePath = await SaveImageAsync(vm.ImageFile);

            await _productService.CreateAsync(vm, imagePath);
            TempData["Success"] = "Product created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            if (product == null) return NotFound();
            await PopulateDropdowns();
            var vm = new ProductViewModel
            {
                Id = product.Id, Name = product.Name, Description = product.Description,
                SKU = product.SKU, Barcode = product.Barcode, BatchNumber = product.BatchNumber,
                CategoryId = product.CategoryId, CompanyId = product.CompanyId,
                PurchasePrice = product.PurchasePrice, SalePrice = product.SalePrice, MRP = product.MRP,
                GSTRate = product.GSTRate, CurrentStock = product.CurrentStock,
                MinStockLevel = product.MinStockLevel, Unit = product.Unit,
                ExpiryDate = product.ExpiryDate
            };
            ViewBag.ExistingImage = product.ImagePath;
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(vm);
            }

            string? imagePath = null;
            if (vm.ImageFile != null && vm.ImageFile.Length > 0)
                imagePath = await SaveImageAsync(vm.ImageFile);

            await _productService.UpdateAsync(id, vm, imagePath);
            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _productService.DeleteAsync(id);
            TempData["Success"] = "Product deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            if (product == null) return NotFound();
            ViewBag.BarcodeImage = string.IsNullOrEmpty(product.Barcode)
                ? null : _barcodeService.GenerateBarcode(product.Barcode);
            return View(product);
        }

        [HttpGet]
        public async Task<IActionResult> Search(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return Json(new List<object>());
            var products = await _productService.SearchAsync(term);
            var result = products.Select(p => new
            {
                p.Id, p.Name, p.SKU, p.Barcode,
                p.SalePrice, p.PurchasePrice, p.MRP,
                p.CurrentStock, p.Unit, p.GSTRate,
                CategoryName = p.Category?.Name
            });
            return Json(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetByBarcode(string barcode)
        {
            var product = await _productService.GetByBarcodeAsync(barcode);
            if (product == null) return NotFound();
            return Json(new
            {
                product.Id, product.Name, product.SKU, product.Barcode,
                product.SalePrice, product.PurchasePrice, product.MRP,
                product.CurrentStock, product.Unit, product.GSTRate
            });
        }

        private async Task PopulateDropdowns()
        {
            var cats = await _catRepo.GetAllAsync();
            var comps = await _compRepo.GetAllAsync();
            ViewBag.Categories = new SelectList(cats, "Id", "Name");
            ViewBag.Companies = new SelectList(comps, "Id", "Name");
            ViewBag.Units = new SelectList(new[] { "Kg", "Gram", "Ltr", "ML", "Bag", "Pkt", "Box", "Bottle", "Piece", "Dozen" });
            ViewBag.GSTRates = new SelectList(new[] { 0, 5, 12, 18, 28 });
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var uploadDir = Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploadDir);
            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadDir, fileName);
            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);
            return $"/images/products/{fileName}";
        }
    }

    // ─── Categories Controller ───────────────────────────────
    [Authorize(Roles = "Admin,Manager")]
    public class CategoriesController : Controller
    {
        private readonly ICategoryRepository _repo;
        public CategoriesController(ICategoryRepository repo) => _repo = repo;

        public async Task<IActionResult> Index() => View(await _repo.GetAllAsync());

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.CreateAsync(model);
            TempData["Success"] = "Category created.";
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
        public async Task<IActionResult> Edit(Category model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.UpdateAsync(model);
            TempData["Success"] = "Category updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.DeleteAsync(id);
            TempData["Success"] = "Category deleted.";
            return RedirectToAction(nameof(Index));
        }
    }

    // ─── Companies Controller ────────────────────────────────
    [Authorize(Roles = "Admin,Manager")]
    public class CompaniesController : Controller
    {
        private readonly ICompanyRepository _repo;
        public CompaniesController(ICompanyRepository repo) => _repo = repo;

        public async Task<IActionResult> Index() => View(await _repo.GetAllAsync());

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Company model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.CreateAsync(model);
            TempData["Success"] = "Company created.";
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
        public async Task<IActionResult> Edit(Company model)
        {
            if (!ModelState.IsValid) return View(model);
            await _repo.UpdateAsync(model);
            TempData["Success"] = "Company updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.DeleteAsync(id);
            TempData["Success"] = "Company deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
