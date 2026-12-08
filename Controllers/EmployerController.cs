using JobPortal.Models;
using JobPortal.Services;
using JobPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Employer")]
    public class EmployerController : Controller
    {
        private readonly JobPortalContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly FileStorageService _files;
        private readonly SubscriptionService _subscriptions;
        private readonly CvPdfService _pdf;

        public EmployerController(
            JobPortalContext db,
            UserManager<ApplicationUser> userManager,
            FileStorageService files,
            SubscriptionService subscriptions,
            CvPdfService pdf)
        {
            _db = db;
            _userManager = userManager;
            _files = files;
            _subscriptions = subscriptions;
            _pdf = pdf;
        }

        private string GetCurrentUserId()
        {
            return _userManager.GetUserId(User)!;
        }

        private async Task<Company?> GetMyCompanyAsync()
        {
            string userId = GetCurrentUserId();
            return await _db.Companies.FirstOrDefaultAsync(c => c.UserId == userId);
        }

        private async Task LoadDropdownsAsync(int? categoryId = null, int? locationId = null)
        {
            var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            var locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();

            ViewBag.Categories = new SelectList(categories, "Id", "Name", categoryId);
            ViewBag.Locations = new SelectList(locations, "Id", "Name", locationId);
        }

        private void ValidateJob(Job job)
        {
            if (job.SalaryMin != null && job.SalaryMax != null && job.SalaryMin > job.SalaryMax)
            {
                ModelState.AddModelError("SalaryMax", "Mức lương tối đa phải lớn hơn hoặc bằng mức lương tối thiểu.");
            }

            if (job.Deadline.Date <= DateTime.Today)
            {
                ModelState.AddModelError("Deadline", "Hạn nộp hồ sơ phải sau ngày hôm nay.");
            }
        }

        // Hiển thị form Hồ sơ công ty
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return View(new Company());
            }
            return View(company);
        }

        // Lưu thông tin Hồ sơ công ty
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Company input, IFormFile? logoFile)
        {
            var company = await GetMyCompanyAsync();

            if (logoFile != null && logoFile.Length > 0)
            {
                string? err = _files.ValidateLogo(logoFile);
                if (err != null)
                {
                    ModelState.AddModelError("logoFile", err);
                }
            }

            if (!ModelState.IsValid)
            {
                if (company != null)
                {
                    input.LogoPath = company.LogoPath;
                }
                return View(input);
            }

            if (company == null)
            {
                company = new Company
                {
                    UserId = GetCurrentUserId(),
                    CreatedAt = DateTime.Now
                };
                _db.Companies.Add(company);
            }

            company.Name = input.Name.Trim();
            company.Description = input.Description?.Trim();
            company.Address = input.Address?.Trim();

            if (logoFile != null && logoFile.Length > 0)
            {
                string newLogo = await _files.SaveLogoAsync(logoFile);
                _files.DeleteLogo(company.LogoPath);
                company.LogoPath = newLogo;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Lưu hồ sơ công ty thành công!";
            return RedirectToAction("Jobs");
        }

        // Danh sách tin tuyển dụng của nhà tuyển dụng hiện tại
        public async Task<IActionResult> Jobs()
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                TempData["Error"] = "Vui lòng tạo hồ sơ công ty trước khi đăng tin.";
                return RedirectToAction("Profile");
            }

            var jobs = await _db.Jobs
                .Include(j => j.Category)
                .Include(j => j.Location)
                .Include(j => j.Applications)
                .Where(j => j.CompanyId == company.Id)
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            ViewBag.CompanyName = company.Name;
            ViewBag.Quota = await _subscriptions.GetQuotaAsync(company.Id);
            return View(jobs);
        }

        // Hiển thị form Đăng tin mới
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                TempData["Info"] = "Bạn cần hoàn tất hồ sơ công ty trước khi đăng tin.";
                return RedirectToAction("Profile");
            }

            ViewBag.Quota = await _subscriptions.GetQuotaAsync(company.Id);
            await LoadDropdownsAsync();
            return View("JobForm", new Job());
        }

        // Xử lý lưu tin tuyển dụng mới (mặc định trạng thái Pending)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Job job)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var quota = await _subscriptions.GetQuotaAsync(company.Id);
            if (!quota.CanPostJob)
            {
                TempData["Error"] = $"Gói {quota.Plan.Name} chỉ cho phép tối đa {quota.MaxActiveJobs} tin đang mở/chờ duyệt. Vui lòng nâng cấp gói hoặc đóng bớt tin cũ.";
                return RedirectToAction("Plans", "Billing");
            }

            ValidateJob(job);
            if (!ModelState.IsValid)
            {
                ViewBag.Quota = quota;
                await LoadDropdownsAsync(job.CategoryId, job.LocationId);
                return View("JobForm", job);
            }

            job.CompanyId = company.Id;
            job.Title = job.Title.Trim();
            job.Description = job.Description.Trim();
            job.Requirements = job.Requirements?.Trim();
            job.Deadline = job.Deadline.Date.AddHours(23).AddMinutes(59);
            job.Status = JobStatus.Pending;
            job.IsDeleted = false;
            job.IsPriorityReview = quota.PriorityApproval;
            job.CreatedAt = DateTime.Now;
            job.UpdatedAt = DateTime.Now;

            _db.Jobs.Add(job);
            await _db.SaveChangesAsync();

            TempData["Success"] = quota.PriorityApproval
                ? "Đăng tin thành công! Tin của bạn được gắn nhãn Ưu tiên kiểm duyệt."
                : "Đăng tin thành công! Tin đang chờ Admin kiểm duyệt.";
            return RedirectToAction("Jobs");
        }

        // Hiển thị form Sửa tin tuyển dụng
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null)
            {
                return NotFound();
            }

            if (job.CompanyId != company.Id)
            {
                return Forbid();
            }

            if (job.Status == JobStatus.Closed)
            {
                TempData["Error"] = "Không thể chỉnh sửa tin tuyển dụng đã đóng.";
                return RedirectToAction("Jobs");
            }

            ViewBag.Quota = await _subscriptions.GetQuotaAsync(company.Id);
            await LoadDropdownsAsync(job.CategoryId, job.LocationId);
            return View("JobForm", job);
        }

        // Xử lý cập nhật tin (tin Approved hoặc Rejected quay về Pending để duyệt lại)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Job input)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null)
            {
                return NotFound();
            }

            if (job.CompanyId != company.Id)
            {
                return Forbid();
            }

            if (job.Status == JobStatus.Closed)
            {
                TempData["Error"] = "Không thể chỉnh sửa tin tuyển dụng đã đóng.";
                return RedirectToAction("Jobs");
            }

            var quota = await _subscriptions.GetQuotaAsync(company.Id);
            if (job.Status == JobStatus.Rejected && !quota.CanPostJob)
            {
                TempData["Error"] = $"Bạn đang đạt giới hạn {quota.MaxActiveJobs} tin hoạt động của {quota.Plan.Name}. Vui lòng nâng cấp gói hoặc đóng bớt tin cũ trước khi gửi duyệt lại.";
                return RedirectToAction("Plans", "Billing");
            }

            ValidateJob(input);
            if (!ModelState.IsValid)
            {
                ViewBag.Quota = quota;
                await LoadDropdownsAsync(input.CategoryId, input.LocationId);
                input.Id = id;
                input.Status = job.Status;
                input.RejectReason = job.RejectReason;
                return View("JobForm", input);
            }

            job.Title = input.Title.Trim();
            job.Description = input.Description.Trim();
            job.Requirements = input.Requirements?.Trim();
            job.SalaryMin = input.SalaryMin;
            job.SalaryMax = input.SalaryMax;
            job.Deadline = input.Deadline.Date.AddHours(23).AddMinutes(59);
            job.CategoryId = input.CategoryId;
            job.LocationId = input.LocationId;

            if (job.Status == JobStatus.Approved || job.Status == JobStatus.Rejected)
            {
                job.Status = JobStatus.Pending;
                job.RejectReason = null;
                job.IsPriorityReview = quota.PriorityApproval;
            }

            job.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Cập nhật tin thành công! Tin sẽ được Admin duyệt lại.";
            return RedirectToAction("Jobs");
        }

        // Đẩy tin nổi bật (ghim đầu trang chủ/danh sách) bằng lượt của gói dịch vụ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BoostJob(int id, bool isUrgent = false)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var (success, message) = await _subscriptions.FeatureJobAsync(company.Id, id, isUrgent);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Jobs");
        }

        // Kho tìm kiếm CV ứng viên công khai (ẩn thông tin liên hệ trước khi mở khóa)
        [HttpGet]
        public async Task<IActionResult> Candidates(string? keyword, bool onlyUnlocked = false)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                TempData["Info"] = "Vui lòng hoàn tất hồ sơ công ty trước khi tìm kiếm ứng viên.";
                return RedirectToAction("Profile");
            }

            var quota = await _subscriptions.GetQuotaAsync(company.Id);
            var unlockedIds = (await _db.CvUnlocks
                .Where(u => u.CompanyId == company.Id)
                .Select(u => u.CandidateCvId)
                .ToListAsync()).ToHashSet();

            var query = _db.CandidateCvs.AsQueryable();
            if (onlyUnlocked)
            {
                query = query.Where(c => unlockedIds.Contains(c.Id));
            }
            else
            {
                query = query.Where(c => c.IsPublic || unlockedIds.Contains(c.Id));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(c =>
                    (c.JobPosition != null && c.JobPosition.ToLower().Contains(kw)) ||
                    (c.Skills != null && c.Skills.ToLower().Contains(kw)) ||
                    (c.Summary != null && c.Summary.ToLower().Contains(kw)) ||
                    (c.Experience != null && c.Experience.ToLower().Contains(kw)) ||
                    (c.Education != null && c.Education.ToLower().Contains(kw)) ||
                    (c.Address != null && c.Address.ToLower().Contains(kw)) ||
                    c.Title.ToLower().Contains(kw));
            }

            var cvs = await query
                .OrderByDescending(c => c.UpdatedAt)
                .Take(60)
                .ToListAsync();

            var vm = new EmployerCandidatesViewModel
            {
                Keyword = keyword,
                OnlyUnlocked = onlyUnlocked,
                Quota = quota,
                Items = cvs.Select(c =>
                {
                    bool unlocked = unlockedIds.Contains(c.Id);
                    return new CandidateSearchItem
                    {
                        CvId = c.Id,
                        DisplayName = unlocked ? c.FullName : SubscriptionService.MaskName(c.FullName),
                        JobPosition = c.JobPosition,
                        Address = c.Address,
                        SkillsPreview = c.Skills,
                        SummaryPreview = c.Summary,
                        IsUploadedFile = c.IsUploadedFile,
                        UpdatedAt = c.UpdatedAt,
                        IsUnlocked = unlocked,
                        MaskedEmail = SubscriptionService.MaskEmail(c.Email),
                        MaskedPhone = SubscriptionService.MaskPhone(c.Phone),
                        FullEmail = unlocked ? c.Email : null,
                        FullPhone = unlocked ? c.Phone : null
                    };
                }).ToList()
            };

            return View(vm);
        }

        // Mở khóa CV ứng viên để xem thông tin liên hệ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlockCv(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var (success, message) = await _subscriptions.UnlockCvAsync(company.Id, id);
            if (!success)
            {
                TempData["Error"] = message;
                return RedirectToAction("Candidates");
            }

            TempData["Success"] = message;
            return RedirectToAction("CandidateCv", new { id = id });
        }

        // Xem chi tiết hồ sơ CV ứng viên đã mở khóa
        [HttpGet]
        public async Task<IActionResult> CandidateCv(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return RedirectToAction("Profile");

            bool unlocked = await _db.CvUnlocks.AnyAsync(u => u.CompanyId == company.Id && u.CandidateCvId == id);
            if (!unlocked)
            {
                TempData["Error"] = "Bạn cần mở khóa CV này trước khi xem thông tin chi tiết và liên hệ.";
                return RedirectToAction("Candidates");
            }

            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            return View(cv);
        }

        // Tải file PDF / file CV đã upload của ứng viên đã mở khóa
        [HttpGet]
        public async Task<IActionResult> DownloadCandidateCv(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return RedirectToAction("Profile");

            bool unlocked = await _db.CvUnlocks.AnyAsync(u => u.CompanyId == company.Id && u.CandidateCvId == id);
            if (!unlocked)
            {
                return Forbid();
            }

            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            if (cv.IsUploadedFile)
            {
                string path = _files.CvPath(cv.UploadedStoredFileName!);
                if (!System.IO.File.Exists(path))
                {
                    TempData["Error"] = "File CV không còn tồn tại trên máy chủ.";
                    return RedirectToAction("CandidateCv", new { id = id });
                }
                string origName = cv.UploadedOriginalFileName ?? _files.SanitizePdfFileName(cv.Title);
                string contentType = _files.GetContentType(origName);
                return PhysicalFile(path, contentType, origName);
            }

            string? avatarDiskPath = _files.AvatarDiskPath(cv.AvatarPath);
            byte[] pdfBytes = _pdf.GeneratePdf(cv, null, avatarDiskPath);
            string fileName = _files.SanitizePdfFileName(cv.FullName + "_" + cv.Title);
            return File(pdfBytes, "application/pdf", fileName);
        }

        // Đóng tin tuyển dụng để ngừng nhận hồ sơ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null)
            {
                return NotFound();
            }

            if (job.CompanyId != company.Id)
            {
                return Forbid();
            }

            if (job.Status != JobStatus.Approved)
            {
                TempData["Error"] = "Chỉ có thể đóng các tin đang ở trạng thái Đang hiển thị.";
                return RedirectToAction("Jobs");
            }

            job.Status = JobStatus.Closed;
            job.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã đóng tin tuyển dụng \"" + job.Title + "\".";
            return RedirectToAction("Jobs");
        }

        // Xóa mềm tin tuyển dụng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null)
            {
                return NotFound();
            }

            if (job.CompanyId != company.Id)
            {
                return Forbid();
            }

            job.IsDeleted = true;
            job.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã xóa tin tuyển dụng \"" + job.Title + "\" (hồ sơ ứng tuyển vẫn được giữ).";
            return RedirectToAction("Jobs");
        }

        // Xem danh sách hồ sơ ứng tuyển của 1 tin
        public async Task<IActionResult> Applications(int id, string status = "all")
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                return RedirectToAction("Profile");
            }

            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null)
            {
                return NotFound();
            }

            if (job.CompanyId != company.Id)
            {
                return Forbid();
            }

            var allApps = await _db.Applications
                .Include(a => a.CandidateCv)
                .Where(a => a.JobId == id)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            ViewBag.Job = job;
            ViewBag.Quota = await _subscriptions.GetQuotaAsync(company.Id);
            ViewBag.TotalCount = allApps.Count;
            ViewBag.SubmittedCount = allApps.Count(a => a.Status == ApplicationStatus.Submitted);
            ViewBag.ViewedCount = allApps.Count(a => a.Status == ApplicationStatus.Viewed);
            ViewBag.AcceptedCount = allApps.Count(a => a.Status == ApplicationStatus.Accepted);
            ViewBag.RejectedCount = allApps.Count(a => a.Status == ApplicationStatus.Rejected);

            if (status == "Submitted")
            {
                ViewBag.CurrentStatus = "Submitted";
                return View(allApps.Where(a => a.Status == ApplicationStatus.Submitted).ToList());
            }
            else if (status == "Viewed")
            {
                ViewBag.CurrentStatus = "Viewed";
                return View(allApps.Where(a => a.Status == ApplicationStatus.Viewed).ToList());
            }
            else if (status == "Accepted")
            {
                ViewBag.CurrentStatus = "Accepted";
                return View(allApps.Where(a => a.Status == ApplicationStatus.Accepted).ToList());
            }
            else if (status == "Rejected")
            {
                ViewBag.CurrentStatus = "Rejected";
                return View(allApps.Where(a => a.Status == ApplicationStatus.Rejected).ToList());
            }

            ViewBag.CurrentStatus = "all";
            return View(allApps);
        }

        // Tải file CV về máy
        [HttpGet]
        public async Task<IActionResult> Download(int id)
        {
            return await ServeCvAsync(id, false);
        }

        // Mở xem trực tiếp file CV PDF trên trình duyệt
        [HttpGet]
        public async Task<IActionResult> ViewCv(int id)
        {
            return await ServeCvAsync(id, true);
        }

        private async Task<IActionResult> ServeCvAsync(int id, bool inline)
        {
            var app = await _db.Applications
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (app == null)
            {
                return NotFound();
            }

            var company = await GetMyCompanyAsync();
            if (company == null || app.Job == null || app.Job.CompanyId != company.Id)
            {
                return Forbid();
            }

            string path = _files.CvPath(app.StoredFileName);
            if (!System.IO.File.Exists(path))
            {
                TempData["Error"] = "File CV không còn tồn tại trên máy chủ.";
                return RedirectToAction("Applications", new { id = app.JobId });
            }

            // Tự động đánh dấu Đã xem khi Nhà tuyển dụng mở/tải CV lần đầu
            if (app.Status == ApplicationStatus.Submitted)
            {
                app.Status = ApplicationStatus.Viewed;
                app.UpdatedAt = DateTime.Now;
                await _db.SaveChangesAsync();
            }

            string contentType = _files.GetContentType(app.OriginalFileName);
            if (inline && contentType == "application/pdf")
            {
                return PhysicalFile(path, contentType);
            }

            return PhysicalFile(path, contentType, app.OriginalFileName);
        }

        // Cập nhật trạng thái hồ sơ (Submitted -> Viewed -> Accepted/Rejected)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, ApplicationStatus status)
        {
            var app = await _db.Applications
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (app == null)
            {
                return NotFound();
            }

            var company = await GetMyCompanyAsync();
            if (company == null || app.Job == null || app.Job.CompanyId != company.Id)
            {
                return Forbid();
            }

            if (!CanTransition(app.Status, status))
            {
                TempData["Error"] = "Chuyển trạng thái không hợp lệ.";
            }
            else
            {
                app.Status = status;
                app.UpdatedAt = DateTime.Now;
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã cập nhật trạng thái hồ sơ của \"" + app.FullName + "\".";
            }

            return RedirectToAction("Applications", new { id = app.JobId });
        }

        private bool CanTransition(ApplicationStatus from, ApplicationStatus to)
        {
            if (from == ApplicationStatus.Submitted && to == ApplicationStatus.Viewed) return true;
            if (from == ApplicationStatus.Viewed && to == ApplicationStatus.Accepted) return true;
            if (from == ApplicationStatus.Viewed && to == ApplicationStatus.Rejected) return true;
            return false;
        }
    }
}
