using System.ComponentModel.DataAnnotations;
using JobPortal.Models.Enums;

namespace JobPortal.Models.Entities;

/// <summary>
/// Thực thể "Application" trong báo cáo. Đặt tên JobApplication để tránh nhầm với
/// các kiểu có sẵn tên Application; bảng trong CSDL vẫn là "Applications".
/// </summary>
public class JobApplication
{
    public int Id { get; set; }

    public int JobId { get; set; }
    public Job Job { get; set; } = null!;

    [Required]
    public string CandidateId { get; set; } = string.Empty;
    public ApplicationUser Candidate { get; set; } = null!;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>Tên file gốc người dùng tải lên (chỉ để hiển thị).</summary>
    [Required, MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Tên file lưu trên đĩa (GUID + đuôi), lưu ngoài wwwroot.</summary>
    [Required, MaxLength(100)]
    public string StoredFileName { get; set; } = string.Empty;

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
