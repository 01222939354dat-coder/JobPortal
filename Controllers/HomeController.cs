using JobPortal.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    public class HomeController : Controller
    {
        private readonly JobPortalContext _db;

        public HomeController(JobPortalContext db)
        {
            _db = db;
        }

        // Trang chủ: hiển thị danh mục, thống kê nhanh và 9 việc làm mới nhất
        public async Task<IActionResult> Index()
        {
            var openJobsQuery = _db.Jobs
                .Where(j => j.Status == JobStatus.Approved && j.Deadline >= DateTime.Today);

            var now = DateTime.Now;
            var jobs = await openJobsQuery
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .OrderByDescending(j => j.IsFeatured && j.FeaturedUntil != null && j.FeaturedUntil >= now)
                .ThenByDescending(j => j.CreatedAt)
                .Take(9)
                .ToListAsync();

            var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            var locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();

            var catGroups = await openJobsQuery
                .GroupBy(j => j.CategoryId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToListAsync();
            var categoryCounts = new Dictionary<int, int>();
            foreach (var item in catGroups)
            {
                categoryCounts[item.Id] = item.Count;
            }

            var locGroups = await openJobsQuery
                .GroupBy(j => j.LocationId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToListAsync();
            var locationCounts = new Dictionary<int, int>();
            foreach (var item in locGroups)
            {
                locationCounts[item.Id] = item.Count;
            }

            ViewBag.Categories = categories;
            ViewBag.Locations = locations;
            ViewBag.TotalOpenJobs = await openJobsQuery.CountAsync();
            ViewBag.TotalCompanies = await _db.Companies.CountAsync();
            ViewBag.TotalCategories = categories.Count;
            ViewBag.CategoryCounts = categoryCounts;
            ViewBag.LocationCounts = locationCounts;

            return View(jobs);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Help()
        {
            return View();
        }

        // Trang thông báo lỗi HTTP (403, 404, 500)
        [Route("Home/Status/{code?}")]
        public IActionResult Status(int code = 500)
        {
            Response.StatusCode = code;
            return View(code);
        }
    }
}
