using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobPortal.Models
{
    public class PaymentOrder
    {
        public int Id { get; set; }

        [Required]
        [StringLength(30)]
        public string OrderCode { get; set; } = string.Empty;

        public int CompanyId { get; set; }
        public int ServicePlanId { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = "VietQR";

        [Required]
        [StringLength(100)]
        public string TransferContent { get; set; } = string.Empty;

        [StringLength(300)]
        public string? TransferNote { get; set; }

        public PaymentOrderStatus Status { get; set; } = PaymentOrderStatus.Pending;

        [StringLength(500)]
        public string? AdminNote { get; set; }

        [StringLength(450)]
        public string? ConfirmedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? TransferredAt { get; set; }
        public DateTime? PaidAt { get; set; }

        public Company? Company { get; set; }
        public ServicePlan? ServicePlan { get; set; }
    }
}
