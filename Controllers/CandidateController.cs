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

        // Danh sách CV trực tuyến & CV tải lên của ứng viên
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

        // Tải lên file CV có sẵn (.pdf, .doc, .docx) vào kho "CV của tôi"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadCv(UploadCvViewModel vm)
        {
            if (string.IsNullOrWhiteSpace(vm.Title))
            {
                TempData["Error"] = "Vui lòng nhập tiêu đề cho CV tải lên.";
                return RedirectToAction("Cvs");
            }

            if (vm.CvFile == null || vm.CvFile.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn tệp CV để tải lên.";
                return RedirectToAction("Cvs");
            }

            string? err = _files.ValidateCv(vm.CvFile);
            if (err != null)
            {
                TempData["Error"] = err;
                return RedirectToAction("Cvs");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            bool hasAny = await _db.CandidateCvs.AnyAsync(c => c.CandidateId == user.Id);
            bool makeDefault = !hasAny || vm.IsDefault;
            if (makeDefault && hasAny)
            {
                await ClearDefaultCvsAsync(user.Id);
            }

            string storedName = await _files.SaveCvAsync(vm.CvFile);
            var cv = new CandidateCv
            {
                CandidateId = user.Id,
                Title = vm.Title.Trim(),
                Template = "uploaded",
                FullName = user.FullName,
                JobPosition = vm.JobPosition?.Trim(),
                Email = user.Email,
                Phone = user.PhoneNumber,
                UploadedOriginalFileName = Path.GetFileName(vm.CvFile.FileName),
                UploadedStoredFileName = storedName,
                IsDefault = makeDefault,
                IsPublic = vm.IsPublic,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _db.CandidateCvs.Add(cv);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã tải lên CV \"{cv.Title}\" thành công!";
            return RedirectToAction("Cvs");
        }

        // Cập nhật tên / vị trí / thay tệp mới cho CV đã tải lên
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUploadedCv(int id, UploadCvViewModel vm)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null || !cv.IsUploadedFile) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            if (string.IsNullOrWhiteSpace(vm.Title))
            {
                TempData["Error"] = "Tiêu đề CV không được để trống.";
                return RedirectToAction("Cvs");
            }

            if (vm.CvFile != null && vm.CvFile.Length > 0)
            {
                string? err = _files.ValidateCv(vm.CvFile);
                if (err != null)
                {
                    TempData["Error"] = err;
                    return RedirectToAction("Cvs");
                }

                string newStored = await _files.SaveCvAsync(vm.CvFile);
                string? oldStored = cv.UploadedStoredFileName;
                cv.UploadedStoredFileName = newStored;
                cv.UploadedOriginalFileName = Path.GetFileName(vm.CvFile.FileName);
                if (!string.IsNullOrWhiteSpace(oldStored))
                {
                    _files.DeleteCv(oldStored);
                }
            }

            cv.Title = vm.Title.Trim();
            cv.JobPosition = vm.JobPosition?.Trim();
            cv.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật CV \"{cv.Title}\" thành công!";
            return RedirectToAction("Cvs");
        }

        // Xem hoặc tải file CV đã upload trong kho "CV của tôi"
        [HttpGet]
        public async Task<IActionResult> ViewUploadedCv(int id, bool download = false)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null || !cv.IsUploadedFile) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            string path = _files.CvPath(cv.UploadedStoredFileName!);
            if (!System.IO.File.Exists(path))
            {
                TempData["Error"] = "Không tìm thấy tệp CV trên máy chủ.";
                return RedirectToAction("Cvs");
            }

            string originalName = cv.UploadedOriginalFileName ?? _files.SanitizePdfFileName(cv.Title);
            string contentType = _files.GetContentType(originalName);
            if (!download && contentType == "application/pdf")
            {
                return PhysicalFile(path, contentType);
            }

            return PhysicalFile(path, contentType, originalName);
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

        // Lưu CV mới (có hỗ trợ upload ảnh đại diện)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCv(CvFormViewModel vm)
        {
            if (vm.AvatarFile != null && vm.AvatarFile.Length > 0)
            {
                string? avatarErr = _files.ValidateAvatar(vm.AvatarFile);
                if (avatarErr != null)
                {
                    ModelState.AddModelError("AvatarFile", avatarErr);
                }
            }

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

            string? savedAvatar = null;
            if (vm.AvatarFile != null && vm.AvatarFile.Length > 0)
            {
                savedAvatar = await _files.SaveAvatarAsync(vm.AvatarFile);
            }

            var cv = new CandidateCv
            {
                CandidateId = uid,
                AvatarPath = savedAvatar,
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

            if (cv.IsUploadedFile)
            {
                TempData["Info"] = "CV tải lên từ máy không thể chỉnh sửa nội dung trực tuyến. Bạn có thể xem, tải lại hoặc tạo mới.";
                return RedirectToAction("Cvs");
            }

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
                IsDefault = cv.IsDefault,
                IsPublic = cv.IsPublic,
                ExistingAvatarPath = cv.AvatarPath
            };

            return View("CvForm", vm);
        }

        // Cập nhật CV (bao gồm đổi / xóa ảnh đại diện)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCv(int id, CvFormViewModel vm)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            if (cv.IsUploadedFile)
            {
                return RedirectToAction("Cvs");
            }

            if (vm.AvatarFile != null && vm.AvatarFile.Length > 0)
            {
                string? avatarErr = _files.ValidateAvatar(vm.AvatarFile);
                if (avatarErr != null)
                {
                    ModelState.AddModelError("AvatarFile", avatarErr);
                }
            }

            if (!ModelState.IsValid)
            {
                vm.Id = id;
                vm.ExistingAvatarPath = cv.AvatarPath;
                return View("CvForm", vm);
            }

            if (vm.IsDefault && !cv.IsDefault)
            {
                await ClearDefaultCvsAsync(uid);
            }

            if (vm.AvatarFile != null && vm.AvatarFile.Length > 0)
            {
                string newAvatar = await _files.SaveAvatarAsync(vm.AvatarFile);
                _files.DeleteAvatar(cv.AvatarPath);
                cv.AvatarPath = newAvatar;
            }
            else if (vm.RemoveAvatar && !string.IsNullOrWhiteSpace(cv.AvatarPath))
            {
                _files.DeleteAvatar(cv.AvatarPath);
                cv.AvatarPath = null;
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

            if (cv.IsUploadedFile)
            {
                return RedirectToAction("ViewUploadedCv", new { id = cv.Id });
            }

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

            if (cv.IsUploadedFile)
            {
                return RedirectToAction("Cvs");
            }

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

            if (cv.IsUploadedFile)
            {
                return RedirectToAction("ViewUploadedCv", new { id = cv.Id, download = true });
            }

            string? avatarDiskPath = _files.AvatarDiskPath(cv.AvatarPath);
            byte[] pdfBytes = _pdf.GeneratePdf(cv, tpl, avatarDiskPath);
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

        // Bật/tắt chế độ công khai CV để nhà tuyển dụng tìm kiếm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublicCv(int id)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == id);
            if (cv == null) return NotFound();

            string uid = _userManager.GetUserId(User)!;
            if (cv.CandidateId != uid) return Forbid();

            cv.IsPublic = !cv.IsPublic;
            cv.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = cv.IsPublic
                ? $"Đã bật công khai CV \"{cv.Title}\" trong kho tìm kiếm nhà tuyển dụng."
                : $"Đã ẩn CV \"{cv.Title}\" khỏi kho tìm kiếm nhà tuyển dụng.";
            return RedirectToAction("Cvs");
        }

        // Xóa CV (xóa kèm file ảnh đại diện / file CV upload nếu có)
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
            string? avatarToDelete = cv.AvatarPath;
            string? uploadedToDelete = cv.UploadedStoredFileName;

            _db.CandidateCvs.Remove(cv);
            await _db.SaveChangesAsync();

            _files.DeleteAvatar(avatarToDelete);
            if (!string.IsNullOrWhiteSpace(uploadedToDelete))
            {
                _files.DeleteCv(uploadedToDelete);
            }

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
            cv.IsPublic = vm.IsPublic;
            cv.UpdatedAt = DateTime.Now;
        }
    }
}
