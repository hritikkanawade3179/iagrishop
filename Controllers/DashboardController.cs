using AgriShop.Services;
using AgriShop.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriShop.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IReportService _reportService;
        public DashboardController(IReportService reportService) => _reportService = reportService;

        public async Task<IActionResult> Index()
        {
            var vm = await _reportService.GetDashboardDataAsync();
            return View(vm);
        }
    }
}
