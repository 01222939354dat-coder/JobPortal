using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobPortal.Data;
using JobPortal.Models.Enums;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class PostController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PostController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string status = "all")
        {
            var query = _context.Jobs
                .AsNoTracking()
                .Include(p => p.Company)
                .Include(p => p.Category)
                .Include(p => p.Location)
                .AsQueryable();

            ViewBag.TotalCount = await _context.Jobs.CountAsync();
            ViewBag.PendingCount = await _context.Jobs.CountAsync(p => p.Status == JobStatus.Pending);
            ViewBag.ApprovedCount = await _context.Jobs.CountAsync(p => p.Status == JobStatus.Approved);
            ViewBag.RejectedCount = await _context.Jobs.CountAsync(p => p.Status == JobStatus.Rejected);
            ViewBag.ClosedCount = await _context.Jobs.CountAsync(p => p.Status == JobStatus.Closed);

            if (!string.IsNullOrWhiteSpace(status)
                && !status.Equals("all", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<JobStatus>(status, true, out var parsedStatus)
                && Enum.IsDefined(typeof(JobStatus), parsedStatus))
            {
                query = query.Where(p => p.Status == parsedStatus);
                ViewBag.CurrentStatus = parsedStatus.ToString();
            }
            else
            {
                ViewBag.CurrentStatus = "all";
            }

            // Ưu tiên đưa tin Pending lên đầu, sau đó sắp xếp theo ngày tạo mới nhất
            var posts = await query
                .OrderByDescending(p => p.Status == JobStatus.Pending)
                .ThenByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var post = await _context.Jobs.FindAsync(id);
            if (post == null)
            {
                TempData["Error"] = "Không tìm thấy tin tuyển dụng!";
                return RedirectToAction(nameof(Index));
            }

            post.Status = JobStatus.Approved;
            post.RejectReason = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã duyệt tin tuyển dụng \"{post.Title}\"!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string rejectReason)
        {
            var post = await _context.Jobs.FindAsync(id);
            if (post == null)
            {
                TempData["Error"] = "Không tìm thấy tin tuyển dụng!";
                return RedirectToAction(nameof(Index));
            }

            // Ràng buộc UC04: Từ chối tin bắt buộc phải nhập lý do
            if (string.IsNullOrWhiteSpace(rejectReason))
            {
                TempData["Error"] = "Vui lòng nhập lý do từ chối tin tuyển dụng!";
                return RedirectToAction(nameof(Index));
            }

            post.Status = JobStatus.Rejected;
            post.RejectReason = rejectReason.Trim();
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã từ chối tin tuyển dụng \"{post.Title}\"!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.Jobs.FindAsync(id);
            if (post == null)
            {
                TempData["Error"] = "Không tìm thấy tin tuyển dụng!";
                return RedirectToAction(nameof(Index));
            }

            // Xóa mềm theo thiết kế MVP
            post.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa tin tuyển dụng!";
            return RedirectToAction(nameof(Index));
        }
    }
}