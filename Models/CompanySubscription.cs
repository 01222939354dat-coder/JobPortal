namespace JobPortal.Models
{
    public class CompanySubscription
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int ServicePlanId { get; set; }
        public int? PaymentOrderId { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

        // Snapshot hạn mức tại thời điểm kích hoạt gói
        public int? MaxActiveJobs { get; set; }
        public int MaxFeaturedJobs { get; set; }
        public int FeaturedDays { get; set; }
        public int? MaxCvUnlocks { get; set; }
        public int? MaxAiUses { get; set; }
        public bool PriorityApproval { get; set; }

        // Bộ đếm đã sử dụng trong kỳ hạn gói
        public int FeaturedUsed { get; set; }
        public int CvUnlocksUsed { get; set; }
        public int AiUsesUsed { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Company? Company { get; set; }
        public ServicePlan? ServicePlan { get; set; }
        public PaymentOrder? PaymentOrder { get; set; }
    }
}
