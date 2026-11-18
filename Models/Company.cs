using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace JobPortal.Models
{
    public class Company
    {
        public int Id { get; set; }

        [ValidateNever]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên công ty không được để trống")]
        [StringLength(200)]
        [Display(Name = "Tên công ty")]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000)]
        [Display(Name = "Giới thiệu công ty")]
        public string? Description { get; set; }

        [StringLength(300)]
        [Display(Name = "Địa chỉ trụ sở")]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? LogoPath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ApplicationUser? User { get; set; }
        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}
