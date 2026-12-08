using System.ComponentModel.DataAnnotations;

namespace JobPortal.ViewModels
{
    public class CvFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề CV (VD: CV Backend .NET)")]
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

        [DataType(DataType.Date)]
        [Display(Name = "Ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(250)]
        [Display(Name = "Liên kết Portfolio / GitHub / LinkedIn")]
        public string? PortfolioUrl { get; set; }

        [StringLength(2000)]
        [Display(Name = "Mục tiêu nghề nghiệp / Giới thiệu bản thân")]
        public string? Summary { get; set; }

        [StringLength(2000)]
        [Display(Name = "Kỹ năng chuyên môn & mềm")]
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

        [Display(Name = "Đặt làm CV mặc định")]
        public bool IsDefault { get; set; }

        [Display(Name = "Cho phép nhà tuyển dụng tìm thấy CV này")]
        public bool IsPublic { get; set; }

        public string? ExistingAvatarPath { get; set; }

        [Display(Name = "Ảnh đại diện (.jpg, .png, .webp - tối đa 2MB)")]
        public IFormFile? AvatarFile { get; set; }

        [Display(Name = "Xóa ảnh đại diện hiện tại")]
        public bool RemoveAvatar { get; set; }
    }

    public class UploadCvViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề CV")]
        [StringLength(150)]
        [Display(Name = "Tiêu đề CV")]
        public string Title { get; set; } = string.Empty;

        [StringLength(120)]
        [Display(Name = "Vị trí ứng tuyển")]
        public string? JobPosition { get; set; }

        [Display(Name = "Tệp CV (.pdf, .doc, .docx - tối đa 5MB)")]
        public IFormFile? CvFile { get; set; }

        [Display(Name = "Đặt làm CV mặc định")]
        public bool IsDefault { get; set; }

        [Display(Name = "Cho phép nhà tuyển dụng tìm thấy CV này")]
        public bool IsPublic { get; set; }
    }
}
