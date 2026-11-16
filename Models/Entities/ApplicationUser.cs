using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace JobPortal.Models.Entities;

/// <summary>Mở rộng AspNetUsers: FullName, IsActive, CreatedAt (mục 3.1.2).</summary>
public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>false = tài khoản bị Admin khóa (UC06).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // R1: Employer có tối đa một Company
    public Company? Company { get; set; }

    // R6: Candidate nộp nhiều hồ sơ
    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
}
