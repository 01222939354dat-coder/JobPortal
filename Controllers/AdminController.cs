using JobPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly JobPortalContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(JobPortalContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // Hiển thị danh sách tin tuyển dụng để Admin kiểm duyệt
        public async Task<IActionResult> Pending(string status = "Pending")
        {
            ViewBag.TotalCount = await _db.Jobs.CountAsync();
            ViewBag.PendingCount = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Pending);
            ViewBag.ApprovedCount = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Approved);
            ViewBag.RejectedCount = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Rejected);
            ViewBag.ClosedCount = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Closed);

            var query = _db.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .AsQueryable();

            if (status == "Pending")
            {
                query = query.Where(j => j.Status == JobStatus.Pending);
                ViewBag.CurrentStatus = "Pending";
            }
            else if (status == "Approved")
            {
                query = query.Where(j => j.Status == JobStatus.Approved);
                ViewBag.CurrentStatus = "Approved";
            }
            else if (status == "Rejected")
            {
                query = query.Where(j => j.Status == JobStatus.Rejected);
                ViewBag.CurrentStatus = "Rejected";
            }
            else if (status == "Closed")
            {
                query = query.Where(j => j.Status == JobStatus.Closed);
                ViewBag.CurrentStatus = "Closed";
            }
            else
            {
                ViewBag.CurrentStatus = "all";
            }

            var list = await query
                .OrderByDescending(j => j.Status == JobStatus.Pending)
                .ThenByDescending(j => j.CreatedAt)
                .ToListAsync();

            return View(list);
        }

        // Xem chi tiết 1 tin trước khi duyệt hoặc từ chối
        public async Task<IActionResult> Review(int id)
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

            return View(job);
        }

        // Duyệt tin tuyển dụng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var job = await _db.Jobs.IgnoreQueryFilters().FirstOrDefaultAsync(j => j.Id == id);
            if (job == null || job.IsDeleted || job.Status == JobStatus.Closed)
            {
                TempData["Error"] = "Tin không còn ở trạng thái chờ duyệt (đã đóng hoặc đã bị xóa).";
                return RedirectToAction("Pending");
            }

            job.Status = JobStatus.Approved;
            job.RejectReason = null;
            job.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã duyệt tin tuyển dụng \"" + job.Title + "\"!";
            return RedirectToAction("Pending");
        }

        // Từ chối tin tuyển dụng (bắt buộc nhập lý do)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            var job = await _db.Jobs.IgnoreQueryFilters().FirstOrDefaultAsync(j => j.Id == id);
            if (job == null || job.IsDeleted || job.Status == JobStatus.Closed)
            {
                TempData["Error"] = "Tin không còn ở trạng thái chờ duyệt (đã đóng hoặc đã bị xóa).";
                return RedirectToAction("Pending");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Vui lòng nhập lý do từ chối tin tuyển dụng.";
                return RedirectToAction("Review", new { id = id });
            }

            reason = reason.Trim();
            if (reason.Length > 500)
            {
                reason = reason.Substring(0, 500);
            }

            job.Status = JobStatus.Rejected;
            job.RejectReason = reason;
            job.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã từ chối tin tuyển dụng \"" + job.Title + "\"!";
            return RedirectToAction("Pending");
        }

        // Xóa mềm tin tuyển dụng vi phạm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteJob(int id)
        {
            var job = await _db.Jobs.FindAsync(id);
            if (job == null)
            {
                TempData["Error"] = "Không tìm thấy tin tuyển dụng.";
                return RedirectToAction("Pending");
            }

            job.IsDeleted = true;
            job.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã xóa mềm tin tuyển dụng \"" + job.Title + "\".";
            return RedirectToAction("Pending");
        }

        // Quản lý danh mục Ngành nghề / Địa điểm
        public async Task<IActionResult> Lookup(string kind = "category")
        {
            if (kind != "location")
            {
                kind = "category";
            }

            ViewBag.Kind = kind;
            var jobCounts = new Dictionary<int, int>();

            if (kind == "location")
            {
                var locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
                foreach (var loc in locations)
                {
                    int count = await _db.Jobs.IgnoreQueryFilters().CountAsync(j => j.LocationId == loc.Id);
                    jobCounts[loc.Id] = count;
                }
                ViewBag.Locations = locations;
            }
            else
            {
                var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
                foreach (var cat in categories)
                {
                    int count = await _db.Jobs.IgnoreQueryFilters().CountAsync(j => j.CategoryId == cat.Id);
                    jobCounts[cat.Id] = count;
                }
                ViewBag.Categories = categories;
            }

            ViewBag.JobCounts = jobCounts;
            return View();
        }

        // Thêm mới hoặc cập nhật tên Ngành nghề / Địa điểm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveLookup(string kind, int id, string name)
        {
            if (kind != "location")
            {
                kind = "category";
            }

            string label = kind == "location" ? "địa điểm" : "ngành nghề";
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên " + label + " không được để trống.";
                return RedirectToAction("Lookup", new { kind = kind });
            }

            name = name.Trim();

            if (kind == "location")
            {
                bool exists = await _db.Locations.AnyAsync(l => l.Name.ToLower() == name.ToLower() && l.Id != id);
                if (exists)
                {
                    TempData["Error"] = "Địa điểm \"" + name + "\" đã tồn tại.";
                    return RedirectToAction("Lookup", new { kind = kind });
                }

                if (id == 0)
                {
                    _db.Locations.Add(new Location { Name = name });
                }
                else
                {
                    var loc = await _db.Locations.FindAsync(id);
                    if (loc == null) return NotFound();
                    loc.Name = name;
                }
            }
            else
            {
                bool exists = await _db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != id);
                if (exists)
                {
                    TempData["Error"] = "Ngành nghề \"" + name + "\" đã tồn tại.";
                    return RedirectToAction("Lookup", new { kind = kind });
                }

                if (id == 0)
                {
                    _db.Categories.Add(new Category { Name = name });
                }
                else
                {
                    var cat = await _db.Categories.FindAsync(id);
                    if (cat == null) return NotFound();
                    cat.Name = name;
                }
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã lưu " + label + " \"" + name + "\" thành công.";
            return RedirectToAction("Lookup", new { kind = kind });
        }

        // Xóa Ngành nghề / Địa điểm (chỉ xóa khi chưa có tin tuyển dụng sử dụng)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteLookup(string kind, int id)
        {
            if (kind != "location")
            {
                kind = "category";
            }

            if (kind == "location")
            {
                var loc = await _db.Locations.FindAsync(id);
                if (loc == null)
                {
                    TempData["Error"] = "Không tìm thấy địa điểm cần xóa.";
                    return RedirectToAction("Lookup", new { kind = kind });
                }

                int inUseCount = await _db.Jobs.IgnoreQueryFilters().CountAsync(j => j.LocationId == id);
                if (inUseCount > 0)
                {
                    TempData["Error"] = "Không thể xóa địa điểm \"" + loc.Name + "\" vì đang có " + inUseCount + " tin tuyển dụng sử dụng.";
                    return RedirectToAction("Lookup", new { kind = kind });
                }

                _db.Locations.Remove(loc);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã xóa địa điểm \"" + loc.Name + "\".";
            }
            else
            {
                var cat = await _db.Categories.FindAsync(id);
                if (cat == null)
                {
                    TempData["Error"] = "Không tìm thấy ngành nghề cần xóa.";
                    return RedirectToAction("Lookup", new { kind = kind });
                }

                int inUseCount = await _db.Jobs.IgnoreQueryFilters().CountAsync(j => j.CategoryId == id);
                if (inUseCount > 0)
                {
                    TempData["Error"] = "Không thể xóa ngành nghề \"" + cat.Name + "\" vì đang có " + inUseCount + " tin tuyển dụng sử dụng.";
                    return RedirectToAction("Lookup", new { kind = kind });
                }

                _db.Categories.Remove(cat);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã xóa ngành nghề \"" + cat.Name + "\".";
            }

            return RedirectToAction("Lookup", new { kind = kind });
        }

        // Danh sách tài khoản người dùng
        public async Task<IActionResult> Users()
        {
            var list = await _userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var roles = new Dictionary<string, string>();
            foreach (var u in list)
            {
                var userRoles = await _userManager.GetRolesAsync(u);
                roles[u.Id] = userRoles.Any() ? string.Join(", ", userRoles) : "Chưa gán vai trò";
            }

            ViewBag.Roles = roles;
            return View(list);
        }

        // Khóa hoặc mở khóa tài khoản (không khóa được Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản!";
                return RedirectToAction("Users");
            }

            string? currentUserId = _userManager.GetUserId(User);
            if (user.Id == currentUserId || await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["Error"] = "Không thể khóa tài khoản Quản trị viên (Admin)!";
                return RedirectToAction("Users");
            }

            user.IsActive = !user.IsActive;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật trạng thái tài khoản!";
                return RedirectToAction("Users");
            }

            if (!user.IsActive)
            {
                await _userManager.UpdateSecurityStampAsync(user);
                TempData["Success"] = "Đã khóa tài khoản \"" + user.Email + "\" và đăng xuất phiên đang hoạt động.";
            }
            else
            {
                TempData["Success"] = "Đã mở khóa tài khoản \"" + user.Email + "\".";
            }

            return RedirectToAction("Users");
        }
    }
}
