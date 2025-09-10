using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFieldBookingManagementWebsite.Models;
using SportsFieldBookingManagementWebsite.Data;

namespace SportsFieldBookingManagementWebsite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Defaults
            ViewBag.TotalFields = 0;
            ViewBag.AveragePrice = 0m;
            ViewBag.PopularFields = new List<object>();

            // 1) Fetch totals and average independently
            try
            {
                var totalFields = await _context.Fields.CountAsync();

                decimal averagePrice = 0m;
                var hasAnySlots = await _context.FieldTimeSlots.AnyAsync();
                if (hasAnySlots)
                {
                    averagePrice = await _context.FieldTimeSlots.AverageAsync(fts => fts.Price);
                }

                ViewBag.TotalFields = totalFields;
                ViewBag.AveragePrice = averagePrice;

                _logger.LogInformation("Home/Index: totals computed => totalFields={TotalFields}, averagePrice={AveragePrice}", totalFields, averagePrice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Home/Index: Failed computing totals/average");
            }

            // 2) Fetch newest fields for highlights; do not overwrite totals on failure
            try
            {
                var popularFields = await _context.Fields
                    .Include(f => f.Reviews)
                    .Include(f => f.FieldTimeSlots)
                    .OrderByDescending(f => f.FieldId)
                    .Take(3)
                    .Select(f => new
                    {
                        Id = f.FieldId,
                        Name = f.Name,
                        Location = f.Location,
                        Type = f.FieldType,
                        Price = f.FieldTimeSlots.Any() ? f.FieldTimeSlots.Average(fts => fts.Price) : 0m,
                        Rating = f.Reviews.Any() ? f.Reviews.Average(r => (double)r.Rating) : 0d,
                        ImageUrl = f.ImageUrl,
                        ReviewCount = f.Reviews.Count
                    })
                    .ToListAsync();

                ViewBag.PopularFields = popularFields;
                _logger.LogInformation("Home/Index: loaded {Count} newest fields", popularFields.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Home/Index: Failed loading newest fields");
            }

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}