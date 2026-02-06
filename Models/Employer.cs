using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using api.Models;

namespace api.Models
{
    public class Employer
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("User")]
        public string UserId { get; set; }

        [Required]
        public string CompanyName { get; set; }

        public string? CompanyLogo { get; set; }
        public string? CompanyAddress { get; set; }
        public string? Website { get; set; }
        public string? Description { get; set; }
        public string? TaxCode { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public User User { get; set; }
        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}