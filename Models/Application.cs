using System.ComponentModel.DataAnnotations;

namespace JobPortal.Models
{
    public class Application
    {
        public int Id { get; set; }
        public int JobId { get; set; }
        public string CandidateId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(100)]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string OriginalFileName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string StoredFileName { get; set; } = string.Empty;

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;
        public DateTime AppliedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public int? CandidateCvId { get; set; }

        public Job? Job { get; set; }
        public ApplicationUser? Candidate { get; set; }
        public CandidateCv? CandidateCv { get; set; }
    }
}
