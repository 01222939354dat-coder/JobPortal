using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobPortal.Models
{
    public class ServicePlan
    {
        public int Id { get; set; }

        [Required]
        [StringLength(30)]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên gói không được để trống")]
        [StringLength(100)]
        [Display(Name = "Tên gói dịch vụ")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Display(Name = "Giá gói (VNĐ)")]
        public decimal Price { get; set; }

        [Display(Name = "Thời hạn (ngày)")]
        public int DurationDays { get; set; } = 30;

        [Display(Name = "Số tin đang mở tối đa")]
        public int? MaxActiveJobs { get; set; }

        [Display(Name = "Số lượt đẩy tin nổi bật")]
        public int MaxFeaturedJobs { get; set; }

        [Display(Name = "Số ngày giữ tin nổi bật")]
        public int FeaturedDays { get; set; }

        [Display(Name = "Số lượt mở khóa CV")]
        public int? MaxCvUnlocks { get; set; }

        [Display(Name = "Số lượt AI HR")]
        public int? MaxAiUses { get; set; }

        [Display(Name = "Ưu tiên duyệt tin")]
        public bool PriorityApproval { get; set; }

        public bool IsActive { get; set; } = true;
        public int DisplayOrder { get; set; }
    }
}
