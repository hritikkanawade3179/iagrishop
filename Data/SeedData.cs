using AgriShop.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace AgriShop.Data
{
    public static class SeedData
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            // Roles
            string[] roles = { "Admin", "Manager", "Cashier", "StoreKeeper" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // Admin user
            if (await userManager.FindByEmailAsync("admin@agrishop.com") == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = "admin@agrishop.com",
                    Email = "admin@agrishop.com",
                    FullName = "System Administrator",
                    EmailConfirmed = true,
                    IsActive = true
                };
                var result = await userManager.CreateAsync(admin, "Admin@123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            // Manager user
            if (await userManager.FindByEmailAsync("manager@agrishop.com") == null)
            {
                var manager = new ApplicationUser
                {
                    UserName = "manager@agrishop.com",
                    Email = "manager@agrishop.com",
                    FullName = "Shop Manager",
                    EmailConfirmed = true,
                    IsActive = true
                };
                var result = await userManager.CreateAsync(manager, "Manager@123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(manager, "Manager");
            }

            // Cashier user
            if (await userManager.FindByEmailAsync("cashier@agrishop.com") == null)
            {
                var cashier = new ApplicationUser
                {
                    UserName = "cashier@agrishop.com",
                    Email = "cashier@agrishop.com",
                    FullName = "Shop Cashier",
                    EmailConfirmed = true,
                    IsActive = true
                };
                var result = await userManager.CreateAsync(cashier, "Cashier@123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(cashier, "Cashier");
            }

            // Categories
            if (!context.Categories.Any())
            {
                var categories = new List<Category>
                {
                    new() { Name = "Fertilizers", Description = "Organic and inorganic fertilizers" },
                    new() { Name = "Chemical Fertilizers", Description = "NPK and chemical based fertilizers" },
                    new() { Name = "Seeds", Description = "All types of agricultural seeds" },
                    new() { Name = "Pesticides", Description = "Pest control chemicals" },
                    new() { Name = "Insecticides", Description = "Insect control chemicals" },
                    new() { Name = "Agriculture Clinic", Description = "Agriculture clinic products and tools" },
                    new() { Name = "Bio Fertilizers", Description = "Biological fertilizers" },
                    new() { Name = "Growth Promoters", Description = "Plant growth regulators" }
                };
                context.Categories.AddRange(categories);
                await context.SaveChangesAsync();
            }

            // Companies
            if (!context.Companies.Any())
            {
                var companies = new List<Company>
                {
                    new() { Name = "Bayer CropScience", Phone = "1800-102-1199", Email = "info@bayer.com", GSTNumber = "27AABCB0000R1ZX" },
                    new() { Name = "Syngenta India", Phone = "1800-209-5917", Email = "info@syngenta.com", GSTNumber = "27AADCS0000R1ZX" },
                    new() { Name = "IFFCO", Phone = "1800-103-1967", Email = "info@iffco.in", GSTNumber = "07AAACI0000R1ZX" },
                    new() { Name = "Coromandel International", Phone = "040-23231671", Email = "info@coromandel.com", GSTNumber = "36AABCC0000R1ZX" },
                    new() { Name = "Mahyco Seeds", Phone = "022-23076101", Email = "info@mahyco.com", GSTNumber = "27AABCM0000R1ZX" },
                    new() { Name = "UPL Limited", Phone = "022-66216000", Email = "info@upl.com", GSTNumber = "27AAACU0000R1ZX" }
                };
                context.Companies.AddRange(companies);
                await context.SaveChangesAsync();
            }

            // Suppliers
            if (!context.Suppliers.Any())
            {
                var suppliers = new List<Supplier>
                {
                    new() { Name = "Agro Distributors Pvt Ltd", Address = "Market Yard, Pune", Phone = "020-24261234", Email = "agrodist@gmail.com", GSTNumber = "27AABCA0000R1ZX" },
                    new() { Name = "Farm Inputs Wholesale", Address = "APMC, Mumbai", Phone = "022-23001234", Email = "farminput@gmail.com", GSTNumber = "27AABCF0000R1ZX" },
                    new() { Name = "Krishi Seva Kendra", Address = "Nashik Road, Nashik", Phone = "0253-2310234", Email = "krishiseva@gmail.com" }
                };
                context.Suppliers.AddRange(suppliers);
                await context.SaveChangesAsync();
            }

            // Customers
            if (!context.Customers.Any())
            {
                var customers = new List<Customer>
                {
                    new() { Name = "Ramesh Patil", Address = "Village Pimple, Tal. Shirur", Phone = "9876543210" },
                    new() { Name = "Suresh Jadhav", Address = "At Post Nighoj, Ahmednagar", Phone = "9988776655" },
                    new() { Name = "Mahendra Salve", Address = "Shrigonda, Ahmednagar", Phone = "9876012345" },
                    new() { Name = "Walk-in Customer", Address = "N/A", Phone = "0000000000" }
                };
                context.Customers.AddRange(customers);
                await context.SaveChangesAsync();
            }

            // Products
            if (!context.Products.Any())
            {
                var cat = context.Categories.ToList();
                var comp = context.Companies.ToList();
                var products = new List<Product>
                {
                    new() { Name = "Urea 45 Kg", SKU = "FERT001", Barcode = "8901234567001", CategoryId = cat[1].Id, CompanyId = comp[2].Id, PurchasePrice = 280, SalePrice = 320, MRP = 350, GSTRate = 0, CurrentStock = 150, MinStockLevel = 20, Unit = "Bag", ExpiryDate = DateTime.Now.AddYears(2) },
                    new() { Name = "DAP 50 Kg", SKU = "FERT002", Barcode = "8901234567002", CategoryId = cat[1].Id, CompanyId = comp[2].Id, PurchasePrice = 1100, SalePrice = 1200, MRP = 1350, GSTRate = 0, CurrentStock = 80, MinStockLevel = 15, Unit = "Bag", ExpiryDate = DateTime.Now.AddYears(2) },
                    new() { Name = "NPK 19:19:19 - 25 Kg", SKU = "FERT003", Barcode = "8901234567003", CategoryId = cat[1].Id, CompanyId = comp[3].Id, PurchasePrice = 850, SalePrice = 950, MRP = 1050, GSTRate = 5, CurrentStock = 60, MinStockLevel = 10, Unit = "Bag", ExpiryDate = DateTime.Now.AddYears(3) },
                    new() { Name = "Hybrid Tomato Seeds 10g", SKU = "SEED001", Barcode = "8901234567004", CategoryId = cat[2].Id, CompanyId = comp[4].Id, PurchasePrice = 180, SalePrice = 220, MRP = 250, GSTRate = 0, CurrentStock = 200, MinStockLevel = 50, Unit = "Pkt", ExpiryDate = DateTime.Now.AddMonths(18) },
                    new() { Name = "BT Cotton Seeds 450g", SKU = "SEED002", Barcode = "8901234567005", CategoryId = cat[2].Id, CompanyId = comp[4].Id, PurchasePrice = 680, SalePrice = 750, MRP = 800, GSTRate = 0, CurrentStock = 120, MinStockLevel = 20, Unit = "Pkt", ExpiryDate = DateTime.Now.AddMonths(12) },
                    new() { Name = "Chlorpyrifos 20% EC 1L", SKU = "PEST001", Barcode = "8901234567006", CategoryId = cat[3].Id, CompanyId = comp[0].Id, PurchasePrice = 320, SalePrice = 380, MRP = 420, GSTRate = 18, CurrentStock = 85, MinStockLevel = 15, Unit = "Ltr", ExpiryDate = DateTime.Now.AddYears(2) },
                    new() { Name = "Imidacloprid 17.8% SL 1L", SKU = "INSC001", Barcode = "8901234567007", CategoryId = cat[4].Id, CompanyId = comp[1].Id, PurchasePrice = 550, SalePrice = 650, MRP = 720, GSTRate = 18, CurrentStock = 40, MinStockLevel = 10, Unit = "Ltr", ExpiryDate = DateTime.Now.AddYears(2) },
                    new() { Name = "Vermicompost 5 Kg", SKU = "BFERT001", Barcode = "8901234567008", CategoryId = cat[0].Id, CompanyId = comp[2].Id, PurchasePrice = 60, SalePrice = 85, MRP = 100, GSTRate = 0, CurrentStock = 300, MinStockLevel = 50, Unit = "Bag", ExpiryDate = DateTime.Now.AddYears(1) },
                    new() { Name = "Mancozeb 75% WP 500g", SKU = "FUNG001", Barcode = "8901234567009", CategoryId = cat[3].Id, CompanyId = comp[5].Id, PurchasePrice = 145, SalePrice = 175, MRP = 195, GSTRate = 18, CurrentStock = 8, MinStockLevel = 20, Unit = "Pkt", ExpiryDate = DateTime.Now.AddMonths(6) },
                    new() { Name = "Potassium Nitrate 1Kg", SKU = "FERT004", Barcode = "8901234567010", CategoryId = cat[1].Id, CompanyId = comp[3].Id, PurchasePrice = 220, SalePrice = 270, MRP = 300, GSTRate = 5, CurrentStock = 55, MinStockLevel = 15, Unit = "Pkt", ExpiryDate = DateTime.Now.AddYears(3) }
                };
                context.Products.AddRange(products);
                await context.SaveChangesAsync();
            }
        }
    }
}
