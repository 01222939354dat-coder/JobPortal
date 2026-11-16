using System.ComponentModel.DataAnnotations;
using JobPortal.Models.Enums;

namespace JobPortal.Models.Entities;

public class Job
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    /// <summary>Yêu cầu ứng viên (cột Requirements, quyết định giữ ở Chương 2).</summary>
    public string? Requirements { get; set; }

    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }

    public DateTime Deadline { get; set; }

    public JobStatus Status { get; set; } = JobStatus.Pending;

    /// <summary>Bắt buộc khi Status = Rejected (UC04).</summary>
    [MaxLength(500)]
    public string? RejectReason { get; set; }

    /// <summary>Xóa mềm; bị loại khỏi mọi truy vấn bằng Global Query Filter.</summary>
    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
}
