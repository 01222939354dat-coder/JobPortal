using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using JobPortal.Models.Entities;

namespace JobPortal.Models.ViewModels
{
    // ==================== ACCOUNT VIEWMODELS (UC01 - UC03) ====================
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 ký tự trở lên")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        [Display(Name = "Xác nhận mật khẩu")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn vai trò tài khoản")]
        [Display(Name = "Bạn là")]
        public string Role { get; set; } = "Candidate"; // Chỉ nhận Candidate hoặc Employer
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool RememberMe { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải từ 6 ký tự trở lên")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        [Display(Name = "Xác nhận mật khẩu mới")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // ==================== EMPLOYER VIEWMODELS (UC07 - UC08) ====================
    public class CompanyProfileViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên công ty không được để trống")]
        [StringLength(200, ErrorMessage = "Tên công ty tối đa 200 ký tự")]
        [Display(Name = "Tên công ty")]
        public string Name { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự")]
        [Display(Name = "Địa chỉ trụ sở")]
        public string? Address { get; set; }

        [Display(Name = "Giới thiệu công ty")]
        public string? Description { get; set; }

        public string? ExistingLogoPath { get; set; }

        [Display(Name = "Logo công ty (.jpg, .png - tối đa 2MB)")]
        public IFormFile? LogoFile { get; set; }
    }

    public class JobFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tiêu đề tin không được để trống")]
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        [Display(Name = "Tiêu đề vị trí tuyển dụng")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngành nghề")]
        [Display(Name = "Ngành nghề")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn địa điểm làm việc")]
        [Display(Name = "Địa điểm làm việc")]
        public int LocationId { get; set; }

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

        public string? CurrentStatus { get; set; }
        public string? RejectReason { get; set; }
    }

    // ==================== CANDIDATE VIEWMODELS (UC11 - UC12) ====================
    public class JobSearchViewModel
    {
        public string? Keyword { get; set; }
        public int? CategoryId { get; set; }
        public int? LocationId { get; set; }

        public List<Job> Jobs { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public List<Location> Locations { get; set; } = new();

        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
    }

    public class ApplyJobViewModel
    {
        [Required]
        public int JobId { get; set; }

        public string? JobTitle { get; set; }
        public string? CompanyName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        [Display(Name = "Họ và tên ứng viên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn tệp CV (.pdf, .doc, .docx)")]
        [Display(Name = "Tệp CV đính kèm (tối đa 5MB)")]
        public IFormFile? CvFile { get; set; }
    }
}