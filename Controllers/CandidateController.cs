using JobPortal.Models;
using JobPortal.Services;
using JobPortal.ViewModels;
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
        private readonly CvPdfService _pdf;

        public CandidateController(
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

        // Danh sách CV trực tuyến của ứng viên
        [HttpGet]
        public async Task<IActionResult> Cvs()
        {
            string uid = _userManager.GetUserId(User)!;
            var list = await _db.CandidateCvs
                .Where(c => c.CandidateId == uid)
                .OrderByDescending(c => c.IsDefault)
                .ThenByDescending(c => c.UpdatedAt)
                .ToListAsync();

            return View(list);
        }

        // Hiển thị form Tạo CV mới
        [HttpGet]
        public async Task<IActionResult> CreateCv()
        {
            var user = await _userManager.GetUserAsync(User);
            var vm = new CvFormViewModel
            {
                Title = "CV ứng tuyển mới",
                Template = "modern",
                FullName = user?.FullName ?? string.Empty,
                Email = user?.Email,
                Phone = user?.PhoneNumber
            };

            return View("CvForm", vm);
        }

        // Lưu CV mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCv(CvFormViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                return View("CvForm", vm);
            }

            string uid = _userManager.GetUserId(User)!;
            bool hasAny = await _db.CandidateCvs.AnyAsync(c => c.CandidateId == uid);
            bool makeDefault = !hasAny || vm.IsDefault;

            if (makeDefault && hasAny)
            {
                await ClearDefaultCvsAsync(uid);
            }

            var cv = new CandidateCv
            {
                CandidateId = uid,
                IsDefault = makeDefault,
                CreatedAt = DateTime.Now
            };
            MapFormToEntity(vm, cv);

            _db.CandidateCvs.Add(cv);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã tạo CV \"{cv.Title}\" thành công!";
            return RedirectToAction("PreviewCv", new { id = cv.Id });
        }

        // Hiển thị form Sửa CV
        [HttpGet]
        public async Task<IActionResult> EditCv(int id)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            var vm = new CvFormViewModel
            {
                Id = cv.Id,
                Title = cv.Title,
                Template = CvPdfService.NormalizeTemplate(cv.Template),
                FullName = cv.FullName,
                JobPosition = cv.JobPosition,
                Email = cv.Email,
                Phone = cv.Phone,
                Address = cv.Address,
                DateOfBirth = cv.DateOfBirth,
                PortfolioUrl = cv.PortfolioUrl,
                Summary = cv.Summary,
                Skills = cv.Skills,
                Education = cv.Education,
                Experience = cv.Experience,
                Projects = cv.Projects,
                Certifications = cv.Certifications,
                Languages = cv.Languages,
                IsDefault = cv.IsDefault
            };

            return View("CvForm", vm);
        }

        // Cập nhật CV
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCv(int id, CvFormViewModel vm)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            if (!ModelState.IsValid)
            {
                vm.Id = id;
                return View("CvForm", vm);
            }

            if (vm.IsDefault && !cv.IsDefault)
            {
                await ClearDefaultCvsAsync(uid);
            }

            cv.IsDefault = vm.IsDefault;
            MapFormToEntity(vm, cv);

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã cập nhật CV \"{cv.Title}\" thành công!";
            return RedirectToAction("PreviewCv", new { id = cv.Id });
        }

        // Xem trước & In CV
        [HttpGet]
        public async Task<IActionResult> PreviewCv(int id, string? tpl = null)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            ViewBag.ActiveTemplate = string.IsNullOrWhiteSpace(tpl)
                ? CvPdfService.NormalizeTemplate(cv.Template)
                : CvPdfService.NormalizeTemplate(tpl);

            return View("CvPreview", cv);
        }

        // Đổi nhanh mẫu thiết kế từ trang xem trước
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeTemplate(int id, string template)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            cv.Template = CvPdfService.NormalizeTemplate(template);
            cv.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã lưu mẫu thiết kế mới cho CV.";
            return RedirectToAction("PreviewCv", new { id = cv.Id });
        }

        // Xuất và tải file PDF thật từ QuestPDF
        [HttpGet]
        public async Task<IActionResult> DownloadCvPdf(int id, string? tpl = null)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            byte[] pdfBytes = _pdf.GeneratePdf(cv, tpl);
            string fileName = _files.SanitizePdfFileName(cv.Title);
            return File(pdfBytes, "application/pdf", fileName);
        }

        // Đặt làm CV mặc định
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefaultCv(int id)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            await ClearDefaultCvsAsync(uid);
            cv.IsDefault = true;
            cv.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã đặt \"{cv.Title}\" làm CV mặc định.";
            return RedirectToAction("Cvs");
        }

        // Xóa CV
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCv(int id)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            bool wasDefault = cv.IsDefault;
            string title = cv.Title;

            _db.CandidateCvs.Remove(cv);
            await _db.SaveChangesAsync();

            if (wasDefault)
            {
                var nextCv = await _db.CandidateCvs
                    .Where(c => c.CandidateId == uid)
                    .OrderByDescending(c => c.UpdatedAt)
                    .FirstOrDefaultAsync();
                if (nextCv != null)
                {
                    nextCv.IsDefault = true;
                    await _db.SaveChangesAsync();
                }
            }

            TempData["Success"] = $"Đã xóa CV \"{title}\".";
            return RedirectToAction("Cvs");
        }

        private async Task ClearDefaultCvsAsync(string uid)
        {
            var currentDefaults = await _db.CandidateCvs
                .Where(c => c.CandidateId == uid && c.IsDefault)
                .ToListAsync();
            foreach (var item in currentDefaults)
            {
                item.IsDefault = false;
            }
        }

        private static void MapFormToEntity(CvFormViewModel vm, CandidateCv cv)
        {
            cv.Title = vm.Title.Trim();
            cv.Template = CvPdfService.NormalizeTemplate(vm.Template);
            cv.FullName = vm.FullName.Trim();
            cv.JobPosition = vm.JobPosition?.Trim();
            cv.Email = vm.Email?.Trim();
            cv.Phone = vm.Phone?.Trim();
            cv.Address = vm.Address?.Trim();
            cv.DateOfBirth = vm.DateOfBirth;
            cv.PortfolioUrl = vm.PortfolioUrl?.Trim();
            cv.Summary = vm.Summary?.Trim();
            cv.Skills = vm.Skills?.Trim();
            cv.Education = vm.Education?.Trim();
            cv.Experience = vm.Experience?.Trim();
            cv.Projects = vm.Projects?.Trim();
            cv.Certifications = vm.Certifications?.Trim();
            cv.Languages = vm.Languages?.Trim();
            cv.UpdatedAt = DateTime.Now;
        }
    }
}
