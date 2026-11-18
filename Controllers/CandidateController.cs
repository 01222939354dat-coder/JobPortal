using JobPortal.Models;
using JobPortal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Candidate")]
    public class CandidateController : Controller
    {
        private readonly JobPortalContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly FileStorageService _files;

        public CandidateController(JobPortalContext db, UserManager<ApplicationUser> userManager, FileStorageService files)
        {
            _db = db;
            _userManager = userManager;
            _files = files;
        }

        // Xem danh sách các hồ sơ ứng tuyển đã nộp (kể cả tin đã đóng hoặc xóa mềm)
        public async Task<IActionResult> Applications()
        {
            string? uid = _userManager.GetUserId(User);
            var list = await _db.Applications
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Company)
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Location)
                .Where(a => a.CandidateId == uid)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            return View(list);
        }

        // Xem hoặc tải lại file CV đã nộp của chính ứng viên
        [HttpGet]
        public async Task<IActionResult> DownloadCv(int id)
        {
            var app = await _db.Applications
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (app == null)
            {
                return NotFound();
            }

            string? uid = _userManager.GetUserId(User);
            if (app.CandidateId != uid)
            {
                return Forbid();
            }

            string path = _files.CvPath(app.StoredFileName);
            if (!System.IO.File.Exists(path))
            {
                TempData["Error"] = "Không tìm thấy tệp CV trên máy chủ.";
                return RedirectToAction("Applications");
            }

            string contentType = _files.GetContentType(app.OriginalFileName);
            if (contentType == "application/pdf")
            {
                return PhysicalFile(path, contentType);
            }

            return PhysicalFile(path, contentType, app.OriginalFileName);
        }
    }
}
