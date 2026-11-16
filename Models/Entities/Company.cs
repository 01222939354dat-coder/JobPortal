using System.ComponentModel.DataAnnotations;

namespace JobPortal.Models.Entities;

public class Company
{
    public int Id { get; set; }

    /// <summary>FK + UNIQUE tới AspNetUsers (quan hệ 1 – 0..1).</summary>
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? LogoPath { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Job> Jobs { get; set; } = new List<Job>();
}
