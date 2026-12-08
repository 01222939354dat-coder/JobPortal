using JobPortal.Models;
using JobPortal.Services;
using JobPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    public class BillingController : Controller
    {
        private readonly JobPortalContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SubscriptionService _subscriptions;

        public BillingController(
            JobPortalContext db,
            UserManager<ApplicationUser> userManager,
            SubscriptionService subscriptions)
        {
            _db = db;
            _userManager = userManager;
            _subscriptions = subscriptions;
        }

        private async Task<Company?> GetMyCompanyAsync()
        {
            string? uid = _userManager.GetUserId(User);
            if (uid == null) return null;
            return await _db.Companies.FirstOrDefaultAsync(c => c.UserId == uid);
        }

        // Bảng giá các gói dịch vụ dành cho Doanh nghiệp
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Plans()
        {
            var plans = await _db.ServicePlans
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Price)
                .ToListAsync();

            var vm = new PlansPageViewModel
            {
                Plans = plans
            };

            if (User.IsInRole("Employer"))
            {
                var company = await GetMyCompanyAsync();
                if (company != null)
                {
                    vm.HasCompany = true;
                    vm.CurrentQuota = await _subscriptions.GetQuotaAsync(company.Id);
                    vm.PendingOrder = await _db.PaymentOrders
                        .Include(o => o.ServicePlan)
                        .Where(o => o.CompanyId == company.Id &&
                                    (o.Status == PaymentOrderStatus.Pending || o.Status == PaymentOrderStatus.WaitingConfirm))
                        .OrderByDescending(o => o.CreatedAt)
                        .FirstOrDefaultAsync();
                }
            }

            return View(vm);
        }

        // Tạo đơn đăng ký gói dịch vụ và chuyển sang trang thanh toán VietQR
        [Authorize(Roles = "Employer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Subscribe(int planId)
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                TempData["Info"] = "Vui lòng hoàn tất hồ sơ công ty trước khi đăng ký gói dịch vụ.";
                return RedirectToAction("Profile", "Employer");
            }

            var plan = await _db.ServicePlans.FirstOrDefaultAsync(p => p.Id == planId && p.IsActive);
            if (plan == null)
            {
                TempData["Error"] = "Gói dịch vụ không tồn tại.";
                return RedirectToAction("Plans");
            }

            if (plan.Price <= 0)
            {
                TempData["Info"] = "Gói Miễn phí đã được kích hoạt mặc định cho doanh nghiệp.";
                return RedirectToAction("Plans");
            }

            // Nếu đã có đơn chờ thanh toán/chờ duyệt cho đúng gói này thì mở lại đơn đó
            var existingOrder = await _db.PaymentOrders
                .Where(o => o.CompanyId == company.Id &&
                            o.ServicePlanId == plan.Id &&
                            (o.Status == PaymentOrderStatus.Pending || o.Status == PaymentOrderStatus.WaitingConfirm))
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (existingOrder != null)
            {
                return RedirectToAction("Checkout", new { id = existingOrder.Id });
            }

            string orderCode;
            do
            {
                orderCode = "JP" + DateTime.Now.ToString("yyyyMMdd") + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            } while (await _db.PaymentOrders.AnyAsync(o => o.OrderCode == orderCode));

            var order = new PaymentOrder
            {
                OrderCode = orderCode,
                CompanyId = company.Id,
                ServicePlanId = plan.Id,
                Amount = plan.Price,
                PaymentMethod = "VietQR",
                TransferContent = $"{orderCode} {plan.Code}",
                Status = PaymentOrderStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _db.PaymentOrders.Add(order);
            await _db.SaveChangesAsync();

            return RedirectToAction("Checkout", new { id = order.Id });
        }

        // Trang thanh toán mô phỏng VietQR
        [Authorize(Roles = "Employer")]
        [HttpGet]
        public async Task<IActionResult> Checkout(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return RedirectToAction("Profile", "Employer");

            var order = await _db.PaymentOrders
                .Include(o => o.ServicePlan)
                .Include(o => o.Company)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            if (order.CompanyId != company.Id) return Forbid();

            return View(order);
        }

        // Nhà tuyển dụng xác nhận đã chuyển khoản -> chuyển trạng thái Chờ Admin đối soát
        [Authorize(Roles = "Employer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkTransferred(int id, string? transferNote)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return RedirectToAction("Profile", "Employer");

            var order = await _db.PaymentOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            if (order.CompanyId != company.Id) return Forbid();

            if (order.Status != PaymentOrderStatus.Pending && order.Status != PaymentOrderStatus.WaitingConfirm)
            {
                TempData["Error"] = "Đơn hàng này không còn ở trạng thái chờ thanh toán.";
                return RedirectToAction("Checkout", new { id = id });
            }

            order.Status = PaymentOrderStatus.WaitingConfirm;
            order.TransferredAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(transferNote))
            {
                string note = transferNote.Trim();
                order.TransferNote = note.Length > 300 ? note.Substring(0, 300) : note;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã ghi nhận thông báo chuyển khoản! Quản trị viên sẽ kiểm tra và kích hoạt gói sớm nhất.";
            return RedirectToAction("History");
        }

        // Hủy đơn thanh toán chưa hoàn tất
        [Authorize(Roles = "Employer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return RedirectToAction("Profile", "Employer");

            var order = await _db.PaymentOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            if (order.CompanyId != company.Id) return Forbid();

            if (order.Status != PaymentOrderStatus.Pending && order.Status != PaymentOrderStatus.WaitingConfirm)
            {
                TempData["Error"] = "Không thể hủy đơn đã hoàn tất hoặc đã đóng.";
                return RedirectToAction("History");
            }

            order.Status = PaymentOrderStatus.Cancelled;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã hủy đơn hàng {order.OrderCode}.";
            return RedirectToAction("History");
        }

        // Lịch sử gói dịch vụ & hóa đơn của doanh nghiệp
        [Authorize(Roles = "Employer")]
        [HttpGet]
        public async Task<IActionResult> History()
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                TempData["Info"] = "Vui lòng tạo hồ sơ công ty trước.";
                return RedirectToAction("Profile", "Employer");
            }

            var vm = new BillingHistoryViewModel
            {
                Quota = await _subscriptions.GetQuotaAsync(company.Id),
                Subscriptions = await _db.CompanySubscriptions
                    .Include(s => s.ServicePlan)
                    .Where(s => s.CompanyId == company.Id)
                    .OrderByDescending(s => s.CreatedAt)
                    .ToListAsync(),
                Orders = await _db.PaymentOrders
                    .Include(o => o.ServicePlan)
                    .Where(o => o.CompanyId == company.Id)
                    .OrderByDescending(o => o.CreatedAt)
                    .ToListAsync()
            };

            return View(vm);
        }

        // Xem & In hóa đơn chi tiết
        [Authorize(Roles = "Employer,Admin")]
        [HttpGet]
        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _db.PaymentOrders
                .Include(o => o.Company)
                    .ThenInclude(c => c!.User)
                .Include(o => o.ServicePlan)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            if (!User.IsInRole("Admin"))
            {
                var company = await GetMyCompanyAsync();
                if (company == null || order.CompanyId != company.Id)
                {
                    return Forbid();
                }
            }

            return View(order);
        }
    }
}
