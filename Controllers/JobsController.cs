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
    public class JobsController : Controller
    {
        private readonly JobPortalContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly FileStorageService _files;
        private readonly CvPdfService _pdf;

        public JobsController(
            JobPortalContext db,
            UserManager<ApplicationUser> userManager,
            FileStorageService files,
            CvPdfService pdf)
        {
            _db = db;
            _userManager = userManager;
            _files = files;
            _pdf = pdf;
        }

        // Truy vấn các tin đang mở (đã duyệt và chưa hết hạn)
        private IQueryable<Job> GetOpenJobsQuery()
        {
            return _db.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .Where(j => j.Status == JobStatus.Approved && j.Deadline >= DateTime.Today);
        }

        private static (string? T2, string? T3) GetKeywordSynonyms(string keyword)
        {
            return keyword switch
            {
                "c#" or "csharp" => (".net", "asp.net"),
                ".net" or "dotnet" => ("c#", "asp.net"),
                "asp.net" => (".net", "c#"),
                "frontend" or "front-end" => ("react", "ui"),
                "reactjs" or "react" => ("frontend", "javascript"),
                "tester" or "qa" => ("kiểm thử", "test"),
                "kiểm thử" => ("tester", "qa"),
                "thực tập" => ("intern", "fresher"),
                "intern" => ("thực tập", "fresher"),
                "ui/ux" or "ui" or "ux" => ("thiết kế", "figma"),
                "backend" or "back-end" => (".net", "java"),
                _ => (null, null)
            };
        }

        // Tìm kiếm, lọc, sắp xếp và phân trang việc làm
        [HttpGet]
        public async Task<IActionResult> Index(JobSearchViewModel vm)
        {
            if (vm.Page < 1)
            {
                vm.Page = 1;
            }

            var query = GetOpenJobsQuery();

            if (!string.IsNullOrWhiteSpace(vm.Keyword))
            {
                string keyword = vm.Keyword.Trim().ToLower();
                var (t2, t3) = GetKeywordSynonyms(keyword);

                if (t2 == null && t3 == null)
                {
                    query = query.Where(j =>
                        j.Title.ToLower().Contains(keyword) ||
                        (j.Company != null && j.Company.Name.ToLower().Contains(keyword)) ||
                        j.Description.ToLower().Contains(keyword) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(keyword)) ||
                        (j.Category != null && j.Category.Name.ToLower().Contains(keyword)));
                }
                else if (t3 == null)
                {
                    string s2 = t2!;
                    query = query.Where(j =>
                        j.Title.ToLower().Contains(keyword) ||
                        (j.Company != null && j.Company.Name.ToLower().Contains(keyword)) ||
                        j.Description.ToLower().Contains(keyword) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(keyword)) ||
                        (j.Category != null && j.Category.Name.ToLower().Contains(keyword)) ||
                        j.Title.ToLower().Contains(s2) ||
                        j.Description.ToLower().Contains(s2) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(s2)));
                }
                else
                {
                    string s2 = t2!;
                    string s3 = t3;
                    query = query.Where(j =>
                        j.Title.ToLower().Contains(keyword) ||
                        (j.Company != null && j.Company.Name.ToLower().Contains(keyword)) ||
                        j.Description.ToLower().Contains(keyword) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(keyword)) ||
                        (j.Category != null && j.Category.Name.ToLower().Contains(keyword)) ||
                        j.Title.ToLower().Contains(s2) ||
                        j.Description.ToLower().Contains(s2) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(s2)) ||
                        j.Title.ToLower().Contains(s3) ||
                        j.Description.ToLower().Contains(s3) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(s3)));
                }
            }

            if (vm.CategoryId != null && vm.CategoryId > 0)
            {
                query = query.Where(j => j.CategoryId == vm.CategoryId);
            }

            if (vm.LocationId != null && vm.LocationId > 0)
            {
                query = query.Where(j => j.LocationId == vm.LocationId);
            }

            if (vm.SalaryMin != null && vm.SalaryMin > 0)
            {
                query = query.Where(j => j.SalaryMax >= vm.SalaryMin || j.SalaryMin >= vm.SalaryMin);
            }

            if (vm.CompanyId != null && vm.CompanyId > 0)
            {
                query = query.Where(j => j.CompanyId == vm.CompanyId);
                var company = await _db.Companies.FindAsync(vm.CompanyId);
                if (company != null)
                {
                    vm.CompanyName = company.Name;
                }
            }

            // Sắp xếp kết quả
            if (vm.Sort == "salary")
            {
                query = query.OrderByDescending(j => j.SalaryMax ?? j.SalaryMin ?? 0)
                             .ThenByDescending(j => j.CreatedAt);
            }
            else if (vm.Sort == "deadline")
            {
                query = query.OrderBy(j => j.Deadline)
                             .ThenByDescending(j => j.CreatedAt);
            }
            else
            {
                var now = DateTime.Now;
                query = query.OrderByDescending(j => j.IsFeatured && j.FeaturedUntil != null && j.FeaturedUntil >= now)
                             .ThenByDescending(j => j.CreatedAt);
            }

            vm.TotalItems = await query.CountAsync();
            vm.TotalPages = (int)Math.Ceiling(vm.TotalItems / (double)vm.PageSize);
            if (vm.TotalPages < 1)
            {
                vm.TotalPages = 1;
            }
            if (vm.Page > vm.TotalPages)
            {
                vm.Page = vm.TotalPages;
            }

            vm.Items = await query
                .Skip((vm.Page - 1) * vm.PageSize)
                .Take(vm.PageSize)
                .ToListAsync();

            var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            var locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
            vm.Categories = new SelectList(categories, "Id", "Name", vm.CategoryId);
            vm.Locations = new SelectList(locations, "Id", "Name", vm.LocationId);

            return View(vm);
        }

        // Xem chi tiết 1 tin tuyển dụng
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var job = await _db.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null)
            {
                return NotFound();
            }

            string? uid = _userManager.GetUserId(User);
            bool isAdmin = User.IsInRole("Admin");
            bool isOwner = uid != null && job.Company != null && job.Company.UserId == uid;

            if (job.Status != JobStatus.Approved && !isAdmin && !isOwner)
            {
                return NotFound();
            }

            ViewBag.IsExpired = job.Status != JobStatus.Approved || job.Deadline < DateTime.Today;

            if (User.IsInRole("Candidate") && uid != null)
            {
                ViewBag.Applied = await _db.Applications.AnyAsync(a => a.JobId == id && a.CandidateId == uid);
                ViewBag.CandidateCvs = await _db.CandidateCvs
                    .Where(c => c.CandidateId == uid && c.UploadedStoredFileName == null)
                    .OrderByDescending(c => c.IsDefault)
                    .ThenByDescending(c => c.UpdatedAt)
                    .ToListAsync();
            }

            ViewBag.RelatedJobs = await GetOpenJobsQuery()
                .Where(j => j.Id != id && (j.CategoryId == job.CategoryId || j.CompanyId == job.CompanyId))
                .OrderByDescending(j => j.CompanyId == job.CompanyId)
                .ThenByDescending(j => j.CreatedAt)
                .Take(4)
                .ToListAsync();

            return View(job);
        }

        // Hiển thị form Nộp CV ứng tuyển
        [Authorize(Roles = "Candidate")]
        [HttpGet]
        public async Task<IActionResult> Apply(int id)
        {
            var job = await GetOpenJobsQuery().FirstOrDefaultAsync(j => j.Id == id);
            if (job == null)
            {
                TempData["Error"] = "Tin tuyển dụng không còn nhận hồ sơ hoặc đã hết hạn.";
                return RedirectToAction("Index");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            bool alreadyApplied = await _db.Applications.AnyAsync(a => a.JobId == id && a.CandidateId == user.Id);
            if (alreadyApplied)
            {
                TempData["Error"] = "Bạn đã ứng tuyển tin này rồi.";
                return RedirectToAction("Details", new { id = id });
            }

            var cvs = await _db.CandidateCvs
                .Where(c => c.CandidateId == user.Id)
                .OrderByDescending(c => c.IsDefault)
                .ThenByDescending(c => c.UpdatedAt)
                .ToListAsync();

            var defaultCv = cvs.FirstOrDefault(c => c.IsDefault) ?? cvs.FirstOrDefault();

            var model = new ApplyViewModel
            {
                JobId = id,
                Job = job,
                FullName = user.FullName,
                Phone = user.PhoneNumber ?? string.Empty,
                CandidateCvs = cvs,
                CvSource = defaultCv != null ? "system" : "upload",
                SelectedCvId = defaultCv?.Id
            };

            return View(model);
        }

        // Xử lý lưu hồ sơ ứng tuyển và file CV
        [Authorize(Roles = "Candidate")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(ApplyViewModel model)
        {
            var job = await GetOpenJobsQuery().FirstOrDefaultAsync(j => j.Id == model.JobId);
            if (job == null)
            {
                TempData["Error"] = "Tin không còn nhận hồ sơ (đã đóng, hết hạn hoặc không tồn tại).";
                return RedirectToAction("Index");
            }

            string uid = _userManager.GetUserId(User)!;
            bool alreadyApplied = await _db.Applications.AnyAsync(a => a.JobId == model.JobId && a.CandidateId == uid);
            if (alreadyApplied)
            {
                TempData["Error"] = "Bạn đã ứng tuyển tin này.";
                return RedirectToAction("Details", new { id = model.JobId });
            }

            bool useSystemCv = string.Equals(model.CvSource, "system", StringComparison.OrdinalIgnoreCase);
            CandidateCv? selectedCv = null;

            if (useSystemCv)
            {
                if (model.SelectedCvId == null)
                {
                    ModelState.AddModelError("SelectedCvId", "Vui lòng chọn một CV đã tạo trên hệ thống.");
                }
                else
                {
                    selectedCv = await _db.CandidateCvs
                        .FirstOrDefaultAsync(c => c.Id == model.SelectedCvId.Value && c.CandidateId == uid);
                    if (selectedCv == null)
                    {
                        ModelState.AddModelError("SelectedCvId", "CV đã chọn không hợp lệ.");
                    }
                    else if (selectedCv.IsUploadedFile &&
                             !System.IO.File.Exists(_files.CvPath(selectedCv.UploadedStoredFileName!)))
                    {
                        ModelState.AddModelError("SelectedCvId", "File CV đã tải lên không còn tồn tại trên máy chủ.");
                    }
                }
            }
            else
            {
                if (model.CvFile == null || model.CvFile.Length == 0)
                {
                    ModelState.AddModelError("CvFile", "Vui lòng chọn file CV.");
                }
                else
                {
                    string? err = _files.ValidateCv(model.CvFile);
                    if (err != null)
                    {
                        ModelState.AddModelError("CvFile", err);
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                model.Job = job;
                model.CandidateCvs = await _db.CandidateCvs
                    .Where(c => c.CandidateId == uid)
                    .OrderByDescending(c => c.IsDefault)
                    .ThenByDescending(c => c.UpdatedAt)
                    .ToListAsync();
                return View(model);
            }

            string originalFileName;
            string storedName;

            if (useSystemCv && selectedCv != null)
            {
                if (selectedCv.IsUploadedFile)
                {
                    storedName = await _files.CopyCvAsync(selectedCv.UploadedStoredFileName!);
                    originalFileName = selectedCv.UploadedOriginalFileName ?? _files.SanitizePdfFileName(selectedCv.Title);
                }
                else
                {
                    string? avatarDiskPath = _files.AvatarDiskPath(selectedCv.AvatarPath);
                    byte[] pdfBytes = _pdf.GeneratePdf(selectedCv, null, avatarDiskPath);
                    storedName = await _files.SaveCvBytesAsync(pdfBytes, ".pdf");
                    originalFileName = _files.SanitizePdfFileName(selectedCv.Title);
                }
            }
            else
            {
                storedName = await _files.SaveCvAsync(model.CvFile!);
                originalFileName = Path.GetFileName(model.CvFile!.FileName);
            }

            try
            {
                var app = new Application
                {
                    JobId = model.JobId,
                    CandidateId = uid,
                    CandidateCvId = useSystemCv ? selectedCv?.Id : null,
                    FullName = model.FullName.Trim(),
                    Phone = model.Phone.Trim(),
                    OriginalFileName = originalFileName,
                    StoredFileName = storedName,
                    Status = ApplicationStatus.Submitted,
                    AppliedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                _db.Applications.Add(app);
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _files.DeleteCv(storedName);
                TempData["Error"] = "Không thể lưu hồ sơ, có thể bạn đã nộp tin này trước đó.";
                return RedirectToAction("Details", new { id = model.JobId });
            }

            TempData["Success"] = "Nộp hồ sơ ứng tuyển vị trí \"" + job.Title + "\" thành công!";
            return RedirectToAction("Applications", "Candidate");
        }
    }
}
