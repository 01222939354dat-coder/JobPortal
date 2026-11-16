using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobPortal.Data;
using JobPortal.Models.Entities;
using JobPortal.Models.Enums;
using JobPortal.Models.ViewModels;

namespace JobPortal.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==================== UC11: TRANG CHỦ - TÌM KIẾM & LỌC VIỆC LÀM (M01) ====================
        [HttpGet]
        public async Task<IActionResult> Index(string? keyword, int? categoryId, int? locationId, int page = 1)
        {
            const int pageSize = 9;
            if (page < 1) page = 1;

            // Chỉ hiển thị tin Approved, chưa xóa mềm và còn hạn nộp (UC11)
            var now = DateTime.Now;
            var query = _context.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .Where(j => j.Status == JobStatus.Approved && j.Deadline >= now);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(j =>
                    j.Title.ToLower().Contains(kw) ||
                    (j.Company != null && j.Company.Name.ToLower().Contains(kw)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(j => j.CategoryId == categoryId.Value);
            }

            if (locationId.HasValue && locationId.Value > 0)
            {
                query = query.Where(j => j.LocationId == locationId.Value);
            }

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var jobs = await query
                .OrderByDescending(j => j.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var viewModel = new JobSearchViewModel
            {
                Keyword = keyword,
                CategoryId = categoryId,
                LocationId = locationId,
                Jobs = jobs,
                Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
                Locations = await _context.Locations.AsNoTracking().OrderBy(l => l.Name).ToListAsync(),
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems
            };

            return View(viewModel);
        }

        // ==================== UC11: CHI TIẾT TIN TUYỂN DỤNG (M02) ====================
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var job = await _context.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
                return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");
            var isOwner = currentUserId != null && job.Company?.UserId == currentUserId;

            // Khách và Ứng viên chỉ được xem tin đã duyệt
            if (job.Status != JobStatus.Approved && !isAdmin && !isOwner)
                return NotFound();

            bool hasApplied = false;
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Candidate") && currentUserId != null)
            {
                hasApplied = await _context.Applications
                    .AnyAsync(a => a.JobId == id && a.CandidateId == currentUserId);
            }

            ViewBag.HasApplied = hasApplied;
            ViewBag.IsExpired = job.Deadline < DateTime.Now || job.Status != JobStatus.Approved;
            return View(job);
        }

        // ==================== M16: XỬ LÝ TRANG LỖI 403 / 404 ====================
        [Route("Home/Error/{statusCode?}")]
        public IActionResult Error(int? statusCode = null)
        {
            ViewBag.StatusCode = statusCode ?? 500;
            return View();
        }
    }
}