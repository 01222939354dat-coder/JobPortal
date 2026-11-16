using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using JobPortal.Data;
using JobPortal.Models.Entities;
using JobPortal.Models.Enums;
using JobPortal.Models.ViewModels;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Employer")]
    public class EmployerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public EmployerController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // ==================== UC07: QUẢN LÝ HỒ SƠ CÔNG TY (M08) ====================
        [HttpGet]
        public async Task<IActionResult> CompanyProfile()
        {
            var userId = _userManager.GetUserId(User)!;
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserId == userId);

            var model = company == null
                ? new CompanyProfileViewModel()
                : new CompanyProfileViewModel
                {
                    Id = company.Id,
                    Name = company.Name,
                    Address = company.Address,
                    Description = company.Description,
                    ExistingLogoPath = company.LogoPath
                };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompanyProfile(CompanyProfileViewModel model)
        {
            var userId = _userManager.GetUserId(User)!;
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserId == userId);
            model.ExistingLogoPath = company?.LogoPath;

            // Kiểm tra file logo (.jpg, .png, dưới 2MB - UC07)
            string? newLogoPath = null;
            if (model.LogoFile != null && model.LogoFile.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                var ext = Path.GetExtension(model.LogoFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("LogoFile", "Logo chỉ chấp nhận định dạng .jpg hoặc .png.");
                }
                else if (model.LogoFile.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("LogoFile", "Dung lượng logo không được vượt quá 2MB.");
                }
                else
                {
                    var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "logos");
                    Directory.CreateDirectory(uploadDir);

                    var fileName = $"{Guid.NewGuid()}{ext}";
                    var fullPath = Path.Combine(uploadDir, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await model.LogoFile.CopyToAsync(stream);
                    }

                    newLogoPath = $"/uploads/logos/{fileName}";
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            if (company == null)
            {
                company = new Company
                {
                    UserId = userId,
                    Name = model.Name.Trim(),
                    Address = model.Address?.Trim(),
                    Description = model.Description?.Trim(),
                    LogoPath = newLogoPath,
                    CreatedAt = DateTime.Now
                };
                _context.Companies.Add(company);
            }
            else
            {
                company.Name = model.Name.Trim();
                company.Address = model.Address?.Trim();
                company.Description = model.Description?.Trim();
                if (newLogoPath != null)
                {
                    company.LogoPath = newLogoPath;
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Lưu hồ sơ công ty thành công!";
            return RedirectToAction(nameof(MyJobs));
        }

        // ==================== UC08: DANH SÁCH TIN CỦA TÔI (M09) ====================
        [HttpGet]
        public async Task<IActionResult> MyJobs()
        {
            var userId = _userManager.GetUserId(User)!;
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserId == userId);

            // Bắt buộc tạo hồ sơ công ty trước khi đăng/quản lý tin (UC07)
            if (company == null)
            {
                TempData["Info"] = "Bạn cần tạo hồ sơ công ty trước khi đăng tin tuyển dụng.";
                return RedirectToAction(nameof(CompanyProfile));
            }

            var jobs = await _context.Jobs
                .AsNoTracking()
                .Include(j => j.Category)
                .Include(j => j.Location)
                .Include(j => j.Applications)
                .Where(j => j.CompanyId == company.Id)
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            ViewBag.CompanyName = company.Name;
            return View(jobs);
        }

        // ==================== UC08: ĐĂNG TIN MỚI (M10) ====================
        [HttpGet]
        public async Task<IActionResult> CreateJob()
        {
            var userId = _userManager.GetUserId(User)!;
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserId == userId);

            if (company == null)
            {
                TempData["Info"] = "Bạn cần hoàn tất hồ sơ công ty trước khi đăng tin.";
                return RedirectToAction(nameof(CompanyProfile));
            }

            await PopulateDropdownsAsync();
            return View(new JobFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateJob(JobFormViewModel model)
        {
            var userId = _userManager.GetUserId(User)!;
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserId == userId);

            if (company == null)
                return RedirectToAction(nameof(CompanyProfile));

            ValidateJobForm(model);

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model.CategoryId, model.LocationId);
                return View(model);
            }

            var job = new Job
            {
                CompanyId = company.Id,
                CategoryId = model.CategoryId,
                LocationId = model.LocationId,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Requirements = model.Requirements?.Trim(),
                SalaryMin = model.SalaryMin,
                SalaryMax = model.SalaryMax,
                Deadline = model.Deadline.Date.AddHours(23).AddMinutes(59),
                Status = JobStatus.Pending, // Mặc định chờ Admin duyệt
                IsDeleted = false,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng tin thành công! Tin của bạn đang chờ Quản trị viên kiểm duyệt.";
            return RedirectToAction(nameof(MyJobs));
        }

        // ==================== UC08: SỬA TIN TUYỂN DỤNG (M10) ====================
        [HttpGet]
        public async Task<IActionResult> EditJob(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var job = await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
                return NotFound();

            // Chống IDOR: Chỉ chủ sở hữu tin mới được phép sửa
            if (job.Company?.UserId != userId)
                return Forbid();

            var model = new JobFormViewModel
            {
                Id = job.Id,
                Title = job.Title,
                CategoryId = job.CategoryId,
                LocationId = job.LocationId,
                Description = job.Description,
                Requirements = job.Requirements,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Deadline = job.Deadline.Date,
                CurrentStatus = job.Status.ToString(),
                RejectReason = job.RejectReason
            };

            await PopulateDropdownsAsync(job.CategoryId, job.LocationId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditJob(int id, JobFormViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var userId = _userManager.GetUserId(User)!;
            var job = await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
                return NotFound();

            // Chống IDOR
            if (job.Company?.UserId != userId)
                return Forbid();

            ValidateJobForm(model);

            if (!ModelState.IsValid)
            {
                model.CurrentStatus = job.Status.ToString();
                model.RejectReason = job.RejectReason;
                await PopulateDropdownsAsync(model.CategoryId, model.LocationId);
                return View(model);
            }

            job.Title = model.Title.Trim();
            job.CategoryId = model.CategoryId;
            job.LocationId = model.LocationId;
            job.Description = model.Description.Trim();
            job.Requirements = model.Requirements?.Trim();
            job.SalaryMin = model.SalaryMin;
            job.SalaryMax = model.SalaryMax;
            job.Deadline = model.Deadline.Date.AddHours(23).AddMinutes(59);
            job.UpdatedAt = DateTime.Now;

            // Quy tắc UC08 (5a): Sửa tin Approved hoặc Rejected thì quay về Pending để duyệt lại
            if (job.Status == JobStatus.Approved || job.Status == JobStatus.Rejected)
            {
                job.Status = JobStatus.Pending;
                job.RejectReason = null;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Cập nhật tin tuyển dụng thành công! Tin đang ở trạng thái chờ duyệt.";
            return RedirectToAction(nameof(MyJobs));
        }

        // ==================== UC08: ĐÓNG TIN & XÓA MỀM TIN ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseJob(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var job = await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
                return NotFound();

            if (job.Company?.UserId != userId)
                return Forbid();

            if (job.Status != JobStatus.Approved)
            {
                TempData["Error"] = "Chỉ có thể đóng các tin đang ở trạng thái Đã duyệt.";
                return RedirectToAction(nameof(MyJobs));
            }

            job.Status = JobStatus.Closed;
            job.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã đóng tin tuyển dụng \"{job.Title}\".";
            return RedirectToAction(nameof(MyJobs));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteJob(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var job = await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
                return NotFound();

            if (job.Company?.UserId != userId)
                return Forbid();

            // Xóa mềm: giữ nguyên lịch sử hồ sơ ứng tuyển của ứng viên
            job.IsDeleted = true;
            job.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã xóa tin tuyển dụng \"{job.Title}\".";
            return RedirectToAction(nameof(MyJobs));
        }

        // ==================== UC09: XEM HỒ SƠ ỨNG TUYỂN & TẢI CV (M11) ====================
        [HttpGet]
        public async Task<IActionResult> JobApplications(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var job = await _context.Jobs
                .Include(j => j.Company)
                .Include(j => j.Applications)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
                return NotFound();

            // Chống IDOR: Chỉ chủ tin mới được xem danh sách ứng viên
            if (job.Company?.UserId != userId)
                return Forbid();

            ViewBag.Job = job;
            var applications = job.Applications
                .OrderByDescending(a => a.AppliedAt)
                .ToList();

            return View(applications);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadCv(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var application = await _context.Applications
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Company)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null || application.Job?.Company == null)
                return NotFound();

            // Chống IDOR: Chỉ chủ tin tuyển dụng mới được tải CV
            if (application.Job.Company.UserId != userId)
                return Forbid();

            // Đọc file CV từ thư mục lưu trữ riêng ngoài wwwroot
            var cvFolder = Path.Combine(_env.ContentRootPath, "PrivateStorage", "CVs");
            var fullPath = Path.Combine(cvFolder, application.StoredFileName);

            if (!System.IO.File.Exists(fullPath))
            {
                TempData["Error"] = "Không tìm thấy tệp CV trên máy chủ.";
                return RedirectToAction(nameof(JobApplications), new { id = application.JobId });
            }

            // Tự động chuyển trạng thái từ Submitted -> Viewed khi Nhà tuyển dụng tải CV xem lần đầu
            if (application.Status == ApplicationStatus.Submitted)
            {
                application.Status = ApplicationStatus.Viewed;
                application.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            var ext = Path.GetExtension(application.OriginalFileName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };

            return PhysicalFile(fullPath, contentType, application.OriginalFileName);
        }

        // ==================== UC10: CẬP NHẬT TRẠNG THÁI HỒ SƠ ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateApplicationStatus(int id, ApplicationStatus status)
        {
            var userId = _userManager.GetUserId(User)!;
            var application = await _context.Applications
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Company)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null || application.Job?.Company == null)
                return NotFound();

            // Chống IDOR
            if (application.Job.Company.UserId != userId)
                return Forbid();

            // Ràng buộc luồng trạng thái UC10: Không cho quay ngược về Submitted
            if (status == ApplicationStatus.Submitted)
            {
                TempData["Error"] = "Không thể chuyển trạng thái hồ sơ quay lại Mới nộp (Submitted).";
                return RedirectToAction(nameof(JobApplications), new { id = application.JobId });
            }

            application.Status = status;
            application.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật trạng thái hồ sơ của \"{application.FullName}\" thành {status}.";
            return RedirectToAction(nameof(JobApplications), new { id = application.JobId });
        }

        // ==================== HELPER METHODS ====================
        private void ValidateJobForm(JobFormViewModel model)
        {
            if (model.SalaryMin.HasValue && model.SalaryMax.HasValue && model.SalaryMin > model.SalaryMax)
            {
                ModelState.AddModelError("SalaryMax", "Mức lương tối đa phải lớn hơn hoặc bằng mức lương tối thiểu.");
            }

            if (model.Deadline.Date <= DateTime.Today)
            {
                ModelState.AddModelError("Deadline", "Hạn nộp hồ sơ phải sau ngày hiện tại.");
            }
        }

        private async Task PopulateDropdownsAsync(int? selectedCategoryId = null, int? selectedLocationId = null)
        {
            var categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            var locations = await _context.Locations.AsNoTracking().OrderBy(l => l.Name).ToListAsync();

            ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedCategoryId);
            ViewBag.Locations = new SelectList(locations, "Id", "Name", selectedLocationId);
        }
    }
}