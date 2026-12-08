namespace JobPortal.Models
{
    public enum JobStatus
    {
        Pending,
        Approved,
        Rejected,
        Closed
    }

    public enum ApplicationStatus
    {
        Submitted,
        Viewed,
        Accepted,
        Rejected
    }

    public enum SubscriptionStatus
    {
        Active,
        Expired,
        Cancelled
    }

    public enum PaymentOrderStatus
    {
        Pending,
        WaitingConfirm,
        Paid,
        Rejected,
        Cancelled
    }
}
