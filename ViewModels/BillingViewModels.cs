using JobPortal.Models;
using JobPortal.Services;

namespace JobPortal.ViewModels
{
    public class PlansPageViewModel
    {
        public List<ServicePlan> Plans { get; set; } = new();
        public CompanyQuotaSummary? CurrentQuota { get; set; }
        public PaymentOrder? PendingOrder { get; set; }
        public bool HasCompany { get; set; }
    }

    public class BillingHistoryViewModel
    {
        public CompanyQuotaSummary Quota { get; set; } = null!;
        public List<CompanySubscription> Subscriptions { get; set; } = new();
        public List<PaymentOrder> Orders { get; set; } = new();
    }

    public class CandidateSearchItem
    {
        public int CvId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string? JobPosition { get; set; }
        public string? Address { get; set; }
        public string? SkillsPreview { get; set; }
        public string? SummaryPreview { get; set; }
        public bool IsUploadedFile { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsUnlocked { get; set; }
        public string MaskedEmail { get; set; } = string.Empty;
        public string MaskedPhone { get; set; } = string.Empty;
        public string? FullEmail { get; set; }
        public string? FullPhone { get; set; }
    }

    public class EmployerCandidatesViewModel
    {
        public string? Keyword { get; set; }
        public bool OnlyUnlocked { get; set; }
        public CompanyQuotaSummary Quota { get; set; } = null!;
        public List<CandidateSearchItem> Items { get; set; } = new();
    }

    public class PlanRevenueStat
    {
        public string PlanName { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }
    }

    public class AdminPaymentsViewModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal ThisMonthRevenue { get; set; }
        public int PaidOrderCount { get; set; }
        public int WaitingConfirmCount { get; set; }
        public int PendingCount { get; set; }
        public int RejectedCount { get; set; }
        public int TotalOrdersCount { get; set; }
        public int ActivePaidCompaniesCount { get; set; }

        public string CurrentStatus { get; set; } = "WaitingConfirm";
        public List<PaymentOrder> Orders { get; set; } = new();
        public List<PlanRevenueStat> RevenueByPlan { get; set; } = new();
        public List<ServicePlan> Plans { get; set; } = new();
    }
}
