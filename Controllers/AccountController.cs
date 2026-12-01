using JobPortal.Models;
using JobPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly JobPortalContext _db;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            JobPortalContext db)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
        }

        // Hiển thị trang Đăng ký
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        // Xử lý Đăng ký tài khoản mới (chỉ cho phép Candidate hoặc Employer)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (model.Role != "Employer" && model.Role != "Candidate")
            {
                ModelState.AddModelError("Role", "Vai trò không hợp lệ. Chỉ được chọn Ứng viên hoặc Nhà tuyển dụng.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string email = model.Email.Trim();
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = model.FullName.Trim(),
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", TranslateIdentityError(error));
                }
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, model.Role);
            TempData["Success"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        // Hiển thị trang Đăng nhập
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }

            var model = new LoginViewModel();
            model.ReturnUrl = returnUrl;
            return View(model);
        }

        // Xử lý Đăng nhập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            // Kiểm tra tài khoản có bị Admin khóa hay không
            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "Tài khoản bị khóa tạm 15 phút do nhập sai quá 5 lần liên tiếp.");
                return View(model);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            // Chuyển trang theo vai trò sau khi đăng nhập
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToAction("Pending", "Admin");
            }
            else if (await _userManager.IsInRoleAsync(user, "Employer"))
            {
                bool hasCompany = await _db.Companies.AnyAsync(c => c.UserId == user.Id);
                if (!hasCompany)
                {
                    TempData["Info"] = "Vui lòng cập nhật hồ sơ công ty trước khi đăng tin tuyển dụng.";
                    return RedirectToAction("Profile", "Employer");
                }
                return RedirectToAction("Jobs", "Employer");
            }
            else
            {
                return RedirectToAction("Index", "Jobs");
            }
        }

        // Đăng xuất khỏi hệ thống
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // Hiển thị trang Đổi mật khẩu
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        // Xử lý Đổi mật khẩu
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", TranslateIdentityError(error));
                }
                return View(model);
            }

            // Vô hiệu hóa các phiên đăng nhập cũ và làm mới phiên hiện tại
            await _userManager.UpdateSecurityStampAsync(user);
            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("ChangePassword");
        }

        private static string TranslateIdentityError(IdentityError error)
        {
            return error.Code switch
            {
                "PasswordTooShort" => "Mật khẩu phải có tối thiểu 8 ký tự.",
                "PasswordRequiresDigit" => "Mật khẩu phải chứa ít nhất 1 chữ số (0-9).",
                "PasswordRequiresLower" => "Mật khẩu phải chứa ít nhất 1 chữ cái thường (a-z).",
                "PasswordRequiresUpper" => "Mật khẩu phải chứa ít nhất 1 chữ cái hoa (A-Z).",
                "PasswordMismatch" => "Mật khẩu hiện tại không chính xác.",
                "DuplicateEmail" or "DuplicateUserName" => "Email này đã được đăng ký tài khoản.",
                _ => error.Description
            };
        }
    }
}
