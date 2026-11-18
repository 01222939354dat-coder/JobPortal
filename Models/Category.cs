using System.ComponentModel.DataAnnotations;

namespace JobPortal.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên ngành nghề không được để trống")]
        [StringLength(100)]
        [Display(Name = "Tên ngành nghề")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}
