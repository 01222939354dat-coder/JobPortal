using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobPortal.Models
{
    public class CandidateCv
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string CandidateId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tiêu đề CV không được để trống")]
        [StringLength(150)]
        [Display(Name = "Tiêu đề CV")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        [Display(Name = "Mẫu thiết kế")]
        public string Template { get; set; } = "modern";

        [Required(ErrorMessage = "Họ và tên không được để trống")]
        [StringLength(100)]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(120)]
        [Display(Name = "Vị trí ứng tuyển")]
        public string? JobPosition { get; set; }

        [StringLength(150)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email liên hệ")]
        public string? Email { get; set; }

        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string? Phone { get; set; }

        [StringLength(250)]
        [Display(Name = "Địa chỉ")]
        public string? Address { get; set; }

        [Display(Name = "Ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(250)]
        [Display(Name = "Liên kết Portfolio / GitHub / LinkedIn")]
        public string? PortfolioUrl { get; set; }

        [StringLength(2000)]
        [Display(Name = "Mục tiêu nghề nghiệp / Giới thiệu bản thân")]
        public string? Summary { get; set; }

        [StringLength(2000)]
        [Display(Name = "Kỹ năng")]
        public string? Skills { get; set; }

        [StringLength(3000)]
        [Display(Name = "Học vấn")]
        public string? Education { get; set; }

        [StringLength(4000)]
        [Display(Name = "Kinh nghiệm làm việc")]
        public string? Experience { get; set; }

        [StringLength(4000)]
        [Display(Name = "Dự án nổi bật")]
        public string? Projects { get; set; }

        [StringLength(2000)]
        [Display(Name = "Chứng chỉ & Giải thưởng")]
        public string? Certifications { get; set; }

        [StringLength(500)]
        [Display(Name = "Ngoại ngữ")]
        public string? Languages { get; set; }

        [StringLength(120)]
        public string? AvatarPath { get; set; }

        [StringLength(255)]
        public string? UploadedOriginalFileName { get; set; }

        [StringLength(100)]
        public string? UploadedStoredFileName { get; set; }

        [NotMapped]
        public bool IsUploadedFile => !string.IsNullOrWhiteSpace(UploadedStoredFileName);

        [Display(Name = "Đặt làm CV mặc định")]
        public bool IsDefault { get; set; }

        [Display(Name = "Cho phép nhà tuyển dụng tìm thấy CV này")]
        public bool IsPublic { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public ApplicationUser? Candidate { get; set; }
    }
}
