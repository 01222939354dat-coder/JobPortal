using System.ComponentModel.DataAnnotations;
using JobPortal.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace JobPortal.ViewModels
{
    public class JobSearchViewModel
    {
        public string? Keyword { get; set; }
        public int? CategoryId { get; set; }
        public int? LocationId { get; set; }
        public int? CompanyId { get; set; }
        public string? CompanyName { get; set; }
        public decimal? SalaryMin { get; set; }
        public string Sort { get; set; } = "newest";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 9;

        public int TotalItems { get; set; }
        public int TotalPages { get; set; }
        public List<Job> Items { get; set; } = new List<Job>();
        public SelectList? Categories { get; set; }
        public SelectList? Locations { get; set; }
    }

    public class ApplyViewModel
    {
        [Required]
        public int JobId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ (gồm 10-11 chữ số, bắt đầu bằng 0).")]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = "";

        [Display(Name = "Nguồn CV ứng tuyển")]
        public string CvSource { get; set; } = "upload"; // "system" hoặc "upload"

        [Display(Name = "Chọn CV đã tạo")]
        public int? SelectedCvId { get; set; }

        [Display(Name = "Tệp CV (.pdf, .doc, .docx)")]
        public IFormFile? CvFile { get; set; }

        [BindNever]
        public Job? Job { get; set; }

        [BindNever]
        public List<CandidateCv> CandidateCvs { get; set; } = new List<CandidateCv>();
    }
}
