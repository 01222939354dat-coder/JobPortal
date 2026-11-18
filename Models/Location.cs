using System.ComponentModel.DataAnnotations;

namespace JobPortal.Models
{
    public class Location
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên địa điểm không được để trống")]
        [StringLength(100)]
        [Display(Name = "Tên địa điểm")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}
