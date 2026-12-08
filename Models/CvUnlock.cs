namespace JobPortal.Models
{
    public class CvUnlock
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int CandidateCvId { get; set; }
        public int? CompanySubscriptionId { get; set; }
        public DateTime UnlockedAt { get; set; } = DateTime.Now;

        public Company? Company { get; set; }
        public CandidateCv? CandidateCv { get; set; }
        public CompanySubscription? CompanySubscription { get; set; }
    }
}
