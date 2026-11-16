using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobPortal.Models.Entities;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // ==================== UC06: DANH SÁCH TÀI KHOẢN (M15) ====================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users
                .AsNoTracking()
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var userRoles = new Dictionary<string, string>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRoles[user.Id] = roles.Any() ? string.Join(", ", roles) : "Chưa gán vai trò";
            }

            ViewBag.UserRoles = userRoles;
            return View(users);
        }

        // ==================== UC06: KHÓA / MỞ KHÓA TÀI KHOẢN ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản!";
                return RedirectToAction(nameof(Index));
            }

            // Ràng buộc UC06 (1a): Không cho phép Admin tự khóa chính mình hoặc khóa Admin khác
            var currentUserId = _userManager.GetUserId(User);
            if (user.Id == currentUserId || await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["Error"] = "Không thể khóa tài khoản Quản trị viên (Admin)!";
                return RedirectToAction(nameof(Index));
            }

            user.IsActive = !user.IsActive;
            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật trạng thái tài khoản!";
                return RedirectToAction(nameof(Index));
            }

            if (!user.IsActive)
            {
                // Cập nhật SecurityStamp để vô hiệu hóa ngay lập tức các phiên đăng nhập đang mở
                await _userManager.UpdateSecurityStampAsync(user);
                TempData["Success"] = $"Đã khóa tài khoản \"{user.Email}\" và đăng xuất phiên đang hoạt động!";
            }
            else
            {
                TempData["Success"] = $"Đã mở khóa tài khoản \"{user.Email}\"!";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}