using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobPortal.Models
{
    public class Job
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }

        [Display(Name = "Ngành nghề")]
        public int CategoryId { get; set; }

        [Display(Name = "Địa điểm")]
        public int LocationId { get; set; }

        [Required(ErrorMessage = "Tiêu đề tin không được để trống")]
        [StringLength(200)]
        [Display(Name = "Tiêu đề vị trí")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mô tả công việc không được để trống")]
        [Display(Name = "Mô tả công việc")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Yêu cầu ứng viên")]
        public string? Requirements { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Mức lương tối thiểu không hợp lệ")]
        [Display(Name = "Lương tối thiểu (VNĐ)")]
        public decimal? SalaryMin { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Mức lương tối đa không hợp lệ")]
        [Display(Name = "Lương tối đa (VNĐ)")]
        public decimal? SalaryMax { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn hạn nộp hồ sơ")]
        [DataType(DataType.Date)]
        [Display(Name = "Hạn nộp hồ sơ")]
        public DateTime Deadline { get; set; } = DateTime.Today.AddDays(30);

        public JobStatus Status { get; set; } = JobStatus.Pending;

        [StringLength(500)]
        public string? RejectReason { get; set; }

        public bool IsDeleted { get; set; }
        public bool IsFeatured { get; set; }
        public DateTime? FeaturedUntil { get; set; }
        public bool IsUrgent { get; set; }
        public bool IsPriorityReview { get; set; }

        [NotMapped]
        public bool IsCurrentlyFeatured => IsFeatured && FeaturedUntil.HasValue && FeaturedUntil.Value >= DateTime.Now;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public Company? Company { get; set; }
        public Category? Category { get; set; }
        public Location? Location { get; set; }
        public ICollection<Application> Applications { get; set; } = new List<Application>();

        public string SalaryText
        {
            get
            {
                if (SalaryMin != null && SalaryMax != null)
                {
                    return SalaryMin.Value.ToString("N0") + " - " + SalaryMax.Value.ToString("N0") + " VNĐ";
                }
                else if (SalaryMin != null)
                {
                    return "Từ " + SalaryMin.Value.ToString("N0") + " VNĐ";
                }
                else if (SalaryMax != null)
                {
                    return "Tới " + SalaryMax.Value.ToString("N0") + " VNĐ";
                }
                else
                {
                    return "Thỏa thuận";
                }
            }
        }
    }
}
