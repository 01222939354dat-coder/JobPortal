using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobPortal.Data;
using JobPortal.Models.Entities;
using JobPortal.Models.Enums;
using JobPortal.Models.ViewModels;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Candidate")]
    public class CandidateController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public CandidateController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // ==================== UC12: NỘP CV ỨNG TUYỂN (M06) ====================
        [HttpGet]
        public async Task<IActionResult> Apply(int jobId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var job = await _context.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == jobId);

            if (job == null)
                return NotFound();

            // Kiểm tra tin còn Approved và chưa hết hạn
            if (job.Status != JobStatus.Approved || job.Deadline < DateTime.Now)
            {
                TempData["Error"] = "Tin tuyển dụng này đã đóng hoặc hết hạn nhận hồ sơ.";
                return RedirectToAction("Details", "Home", new { id = jobId });
            }

            // Kiểm tra chống nộp trùng (UC12)
            var alreadyApplied = await _context.Applications
                .AnyAsync(a => a.JobId == jobId && a.CandidateId == user.Id);

            if (alreadyApplied)
            {
                TempData["Error"] = "Bạn đã nộp hồ sơ cho vị trí này rồi.";
                return RedirectToAction(nameof(MyApplications));
            }

            var model = new ApplyJobViewModel
            {
                JobId = job.Id,
                JobTitle = job.Title,
                CompanyName = job.Company?.Name,
                FullName = user.FullName
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(ApplyJobViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var job = await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == model.JobId);

            if (job == null)
                return NotFound();

            model.JobTitle = job.Title;
            model.CompanyName = job.Company?.Name;

            // Bảo mật #6: Kiểm tra lại tin còn Approved và chưa quá Deadline tại thời điểm POST
            if (job.Status != JobStatus.Approved || job.Deadline < DateTime.Now)
            {
                TempData["Error"] = "Rất tiếc, tin tuyển dụng này đã ngừng nhận hồ sơ hoặc đã hết hạn.";
                return RedirectToAction("Details", "Home", new { id = job.Id });
            }

            // Kiểm tra nộp trùng
            var alreadyApplied = await _context.Applications
                .AnyAsync(a => a.JobId == job.Id && a.CandidateId == user.Id);

            if (alreadyApplied)
            {
                TempData["Error"] = "Bạn đã ứng tuyển công việc này trước đó.";
                return RedirectToAction(nameof(MyApplications));
            }

            // Kiểm tra file CV (.pdf, .doc, .docx, dưới 5MB - Bảo mật #3)
            if (model.CvFile == null || model.CvFile.Length == 0)
            {
                ModelState.AddModelError("CvFile", "Vui lòng chọn tệp CV để tải lên.");
            }
            else
            {
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx" };
                var ext = Path.GetExtension(model.CvFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("CvFile", "Chỉ chấp nhận tệp CV định dạng .pdf, .doc hoặc .docx.");
                }
                else if (model.CvFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("CvFile", "Dung lượng tệp CV tối đa là 5MB.");
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            // Lưu file CV bằng tên GUID ngoài thư mục wwwroot để bảo mật
            var cvFolder = Path.Combine(_env.ContentRootPath, "PrivateStorage", "CVs");
            Directory.CreateDirectory(cvFolder);

            var fileExt = Path.GetExtension(model.CvFile!.FileName).ToLowerInvariant();
            var storedFileName = $"{Guid.NewGuid()}{fileExt}";
            var fullPath = Path.Combine(cvFolder, storedFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await model.CvFile.CopyToAsync(stream);
            }

            var application = new JobApplication
            {
                JobId = job.Id,
                CandidateId = user.Id,
                FullName = model.FullName.Trim(),
                Phone = model.Phone.Trim(),
                OriginalFileName = Path.GetFileName(model.CvFile.FileName),
                StoredFileName = storedFileName,
                Status = ApplicationStatus.Submitted,
                AppliedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _context.Applications.Add(application);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Nộp hồ sơ ứng tuyển vị trí \"{job.Title}\" thành công!";
            return RedirectToAction(nameof(MyApplications));
        }

        // ==================== UC13: XEM HỒ SƠ ĐÃ NỘP (M07) ====================
        [HttpGet]
        public async Task<IActionResult> MyApplications()
        {
            var userId = _userManager.GetUserId(User)!;

            // Dùng IgnoreQueryFilters() để ứng viên vẫn xem được lịch sử kể cả khi Employer đã xóa mềm tin
            var applications = await _context.Applications
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Company)
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Location)
                .Where(a => a.CandidateId == userId)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            return View(applications);
        }
    }
}