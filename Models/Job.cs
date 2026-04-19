using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace api.Models
{
    public class Job
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Title { get; set; }

        public string Description { get; set; }
        public string Requirements { get; set; }
        public string Benefits { get; set; }
        public decimal SalaryFrom { get; set; }
        public decimal SalaryTo { get; set; }
        public string Location { get; set; }
        public string JobType { get; set; } // Full-time, Part-time, Contract, etc.
        public string ExperienceLevel { get; set; } // Entry, Mid, Senior, etc.
        public DateTime Deadline { get; set; }
        public bool IsActive { get; set; } = true;
        public int Views { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Admin approval fields
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public DateTime? ApprovedAt { get; set; }
        public string? RejectedReason { get; set; }

        [ForeignKey("Employer")]
        public int EmployerId { get; set; }

        // Navigation properties - ĐẢM BẢO CÓ 2 PROPERTIES NÀY
        public Employer Employer { get; set; }
        public ICollection<JobApplication> JobApplications { get; set; } = new List<JobApplication>();
        public ICollection<SavedJob> SavedJobs { get; set; } = new List<SavedJob>();
        public ICollection<JobReport> JobReports { get; set; } = new List<JobReport>();
    }
}