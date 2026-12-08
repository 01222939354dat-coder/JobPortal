using JobPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Services
{
    public class CompanyQuotaSummary
    {
        public ServicePlan Plan { get; set; } = null!;
        public CompanySubscription? ActiveSubscription { get; set; }
        public bool IsPaidPlan { get; set; }
        public DateTime? ExpiresAt { get; set; }

        public int ActiveJobCount { get; set; }
        public int? MaxActiveJobs { get; set; }
        public bool CanPostJob => MaxActiveJobs == null || ActiveJobCount < MaxActiveJobs.Value;

        public int FeaturedUsed { get; set; }
        public int MaxFeaturedJobs { get; set; }
        public int FeaturedDays { get; set; }
        public int RemainingFeaturedJobs => Math.Max(0, MaxFeaturedJobs - FeaturedUsed);
        public bool CanFeatureJob => RemainingFeaturedJobs > 0 && FeaturedDays > 0;

        public int CvUnlocksUsed { get; set; }
        public int? MaxCvUnlocks { get; set; }
        public int? RemainingCvUnlocks => MaxCvUnlocks == null ? null : Math.Max(0, MaxCvUnlocks.Value - CvUnlocksUsed);
        public bool CanUnlockCv => MaxCvUnlocks == null || CvUnlocksUsed < MaxCvUnlocks.Value;

        public int AiUsesUsed { get; set; }
        public int? MaxAiUses { get; set; }
        public int? RemainingAiUses => MaxAiUses == null ? null : Math.Max(0, MaxAiUses.Value - AiUsesUsed);
        public bool CanUseAi => MaxAiUses == null || AiUsesUsed < MaxAiUses.Value;

        public bool PriorityApproval { get; set; }
    }

    public class SubscriptionService
    {
        private readonly JobPortalContext _db;

        public SubscriptionService(JobPortalContext db)
        {
            _db = db;
        }

        private static ServicePlan DefaultFreeFallback() => new ServicePlan
        {
            Code = "FREE",
            Name = "Gói Miễn phí",
            Price = 0,
            DurationDays = 30,
            MaxActiveJobs = 2,
            MaxFeaturedJobs = 0,
            FeaturedDays = 0,
            MaxCvUnlocks = 0,
            MaxAiUses = 2,
            PriorityApproval = false
        };

        public async Task<CompanyQuotaSummary> GetQuotaAsync(int companyId)
        {
            DateTime now = DateTime.Now;

            var expiredSubs = await _db.CompanySubscriptions
                .Where(s => s.CompanyId == companyId && s.Status == SubscriptionStatus.Active && s.EndDate < now)
                .ToListAsync();
            if (expiredSubs.Count > 0)
            {
                foreach (var s in expiredSubs)
                {
                    s.Status = SubscriptionStatus.Expired;
                }
                await _db.SaveChangesAsync();
            }

            var activeSub = await _db.CompanySubscriptions
                .Include(s => s.ServicePlan)
                .Where(s => s.CompanyId == companyId && s.Status == SubscriptionStatus.Active && s.EndDate >= now)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefaultAsync();

            var freePlan = await _db.ServicePlans.FirstOrDefaultAsync(p => p.Code == "FREE") ?? DefaultFreeFallback();

            // Đếm tin đang sử dụng hạn mức (Pending hoặc Approved chưa hết hạn)
            int activeJobCount = await _db.Jobs
                .CountAsync(j => j.CompanyId == companyId &&
                                 (j.Status == JobStatus.Pending ||
                                  (j.Status == JobStatus.Approved && j.Deadline >= DateTime.Today)));

            if (activeSub != null && activeSub.ServicePlan != null)
            {
                return new CompanyQuotaSummary
                {
                    Plan = activeSub.ServicePlan,
                    ActiveSubscription = activeSub,
                    IsPaidPlan = activeSub.ServicePlan.Price > 0,
                    ExpiresAt = activeSub.EndDate,
                    ActiveJobCount = activeJobCount,
                    MaxActiveJobs = activeSub.MaxActiveJobs,
                    FeaturedUsed = activeSub.FeaturedUsed,
                    MaxFeaturedJobs = activeSub.MaxFeaturedJobs,
                    FeaturedDays = activeSub.FeaturedDays,
                    CvUnlocksUsed = activeSub.CvUnlocksUsed,
                    MaxCvUnlocks = activeSub.MaxCvUnlocks,
                    AiUsesUsed = activeSub.AiUsesUsed,
                    MaxAiUses = activeSub.MaxAiUses,
                    PriorityApproval = activeSub.PriorityApproval
                };
            }

            var company = await _db.Companies.FindAsync(companyId);
            return new CompanyQuotaSummary
            {
                Plan = freePlan,
                ActiveSubscription = null,
                IsPaidPlan = false,
                ExpiresAt = null,
                ActiveJobCount = activeJobCount,
                MaxActiveJobs = freePlan.MaxActiveJobs,
                FeaturedUsed = 0,
                MaxFeaturedJobs = freePlan.MaxFeaturedJobs,
                FeaturedDays = freePlan.FeaturedDays,
                CvUnlocksUsed = 0,
                MaxCvUnlocks = freePlan.MaxCvUnlocks,
                AiUsesUsed = company?.FreeAiUsesUsed ?? 0,
                MaxAiUses = freePlan.MaxAiUses,
                PriorityApproval = freePlan.PriorityApproval
            };
        }

        public async Task<CompanyQuotaSummary> ConsumeAiUseAsync(int companyId)
        {
            var quota = await GetQuotaAsync(companyId);
            if (quota.ActiveSubscription != null)
            {
                quota.ActiveSubscription.AiUsesUsed++;
                await _db.SaveChangesAsync();
            }
            else
            {
                var company = await _db.Companies.FindAsync(companyId);
                if (company != null)
                {
                    company.FreeAiUsesUsed++;
                    await _db.SaveChangesAsync();
                }
            }
            return await GetQuotaAsync(companyId);
        }

        public async Task<(bool Success, string Message)> FeatureJobAsync(int companyId, int jobId, bool isUrgent)
        {
            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.CompanyId == companyId);
            if (job == null)
            {
                return (false, "Không tìm thấy tin tuyển dụng thuộc công ty của bạn.");
            }

            if (job.Status != JobStatus.Approved || job.Deadline < DateTime.Today)
            {
                return (false, "Chỉ có thể đẩy nổi bật các tin đang hiển thị và còn hạn nộp.");
            }

            if (job.IsCurrentlyFeatured)
            {
                return (false, "Tin tuyển dụng này hiện đã ở trạng thái Nổi bật.");
            }

            var quota = await GetQuotaAsync(companyId);
            if (quota.ActiveSubscription == null || !quota.CanFeatureJob)
            {
                return (false, "Bạn đã hết lượt đẩy tin nổi bật trong gói hiện tại. Vui lòng nâng cấp gói dịch vụ.");
            }

            job.IsFeatured = true;
            job.IsUrgent = isUrgent;
            job.FeaturedUntil = DateTime.Now.AddDays(quota.FeaturedDays);
            job.UpdatedAt = DateTime.Now;

            quota.ActiveSubscription.FeaturedUsed++;
            await _db.SaveChangesAsync();

            return (true, $"Đã đẩy nổi bật tin \"{job.Title}\" trong {quota.FeaturedDays} ngày!");
        }

        public async Task<(bool Success, string Message)> UnlockCvAsync(int companyId, int cvId)
        {
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == cvId);
            if (cv == null || !cv.IsPublic)
            {
                return (false, "Hồ sơ CV này không tồn tại hoặc ứng viên đã tắt chế độ công khai.");
            }

            bool alreadyUnlocked = await _db.CvUnlocks.AnyAsync(u => u.CompanyId == companyId && u.CandidateCvId == cvId);
            if (alreadyUnlocked)
            {
                return (true, "Bạn đã mở khóa CV này trước đó.");
            }

            var quota = await GetQuotaAsync(companyId);
            if (quota.ActiveSubscription == null || !quota.CanUnlockCv)
            {
                return (false, "Bạn đã hết lượt mở khóa CV ứng viên. Vui lòng nâng cấp gói Pro hoặc Enterprise.");
            }

            _db.CvUnlocks.Add(new CvUnlock
            {
                CompanyId = companyId,
                CandidateCvId = cvId,
                CompanySubscriptionId = quota.ActiveSubscription.Id,
                UnlockedAt = DateTime.Now
            });

            quota.ActiveSubscription.CvUnlocksUsed++;
            await _db.SaveChangesAsync();

            return (true, "Mở khóa thông tin liên hệ ứng viên thành công!");
        }

        public async Task<(bool Success, string Message, CompanySubscription? Sub)> ConfirmOrderAsync(
            int orderId,
            string adminUserId,
            string? adminNote)
        {
            var order = await _db.PaymentOrders
                .Include(o => o.ServicePlan)
                .Include(o => o.Company)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null || order.ServicePlan == null)
            {
                return (false, "Không tìm thấy đơn thanh toán.", null);
            }

            if (order.Status != PaymentOrderStatus.Pending && order.Status != PaymentOrderStatus.WaitingConfirm)
            {
                return (false, "Chỉ có thể xác nhận đơn đang chờ thanh toán hoặc chờ đối soát.", null);
            }

            DateTime now = DateTime.Now;
            order.Status = PaymentOrderStatus.Paid;
            order.PaidAt = now;
            order.ConfirmedByUserId = adminUserId;
            if (!string.IsNullOrWhiteSpace(adminNote))
            {
                order.AdminNote = adminNote.Trim();
            }

            var currentActives = await _db.CompanySubscriptions
                .Where(s => s.CompanyId == order.CompanyId && s.Status == SubscriptionStatus.Active)
                .ToListAsync();

            DateTime endDate = now.AddDays(order.ServicePlan.DurationDays);
            foreach (var oldSub in currentActives)
            {
                // Nếu gia hạn đúng gói hiện tại và vẫn còn hạn thì cộng dồn số ngày còn lại
                if (oldSub.ServicePlanId == order.ServicePlanId && oldSub.EndDate > now)
                {
                    endDate = oldSub.EndDate.AddDays(order.ServicePlan.DurationDays);
                }
                oldSub.Status = SubscriptionStatus.Cancelled;
            }

            var newSub = new CompanySubscription
            {
                CompanyId = order.CompanyId,
                ServicePlanId = order.ServicePlanId,
                PaymentOrderId = order.Id,
                StartDate = now,
                EndDate = endDate,
                Status = SubscriptionStatus.Active,
                MaxActiveJobs = order.ServicePlan.MaxActiveJobs,
                MaxFeaturedJobs = order.ServicePlan.MaxFeaturedJobs,
                FeaturedDays = order.ServicePlan.FeaturedDays,
                MaxCvUnlocks = order.ServicePlan.MaxCvUnlocks,
                MaxAiUses = order.ServicePlan.MaxAiUses,
                PriorityApproval = order.ServicePlan.PriorityApproval,
                CreatedAt = now
            };
            _db.CompanySubscriptions.Add(newSub);

            // Tự động gắn PriorityApproval cho các tin Pending hiện có nếu gói mới hỗ trợ ưu tiên duyệt
            if (order.ServicePlan.PriorityApproval)
            {
                var pendingJobs = await _db.Jobs
                    .Where(j => j.CompanyId == order.CompanyId && j.Status == JobStatus.Pending && !j.IsPriorityReview)
                    .ToListAsync();
                foreach (var j in pendingJobs)
                {
                    j.IsPriorityReview = true;
                }
            }

            await _db.SaveChangesAsync();
            return (true, $"Đã kích hoạt {order.ServicePlan.Name} cho \"{order.Company?.Name}\" đến {endDate:dd/MM/yyyy}.", newSub);
        }

        public static string MaskName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "Ứng viên ẩn danh";
            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                return parts[0].Substring(0, 1) + "***";
            }
            return string.Join(" ", parts.Select((p, idx) => idx == parts.Length - 1 ? p.Substring(0, 1) + "***" : p));
        }

        public static string MaskEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return "Chưa cập nhật";
            int at = email.IndexOf('@');
            if (at <= 1) return "***@***";
            return email.Substring(0, Math.Min(2, at)) + "***" + email.Substring(at);
        }

        public static string MaskPhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return "Chưa cập nhật";
            string s = phone.Trim();
            if (s.Length <= 4) return "****";
            return s.Substring(0, 3) + "****" + s.Substring(s.Length - 2);
        }
    }
}
