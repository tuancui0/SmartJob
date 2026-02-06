using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace api.Models
{
    public class JobApplication
    {
        [Key]
        public int Id { get; set; }

        public string CoverLetter { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Reviewed, Accepted, Rejected
        public DateTime AppliedDate { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedDate { get; set; }
        public string? Feedback { get; set; }

        [ForeignKey("Job")]
        public int JobId { get; set; }

        [ForeignKey("CandidateProfile")]
        public int CandidateProfileId { get; set; }

        [ForeignKey("CV")]
        public int? CVId { get; set; } // Optional

        // Navigation properties
        public Job Job { get; set; }
        public CandidateProfile CandidateProfile { get; set; }
        public CV? CV { get; set; }
    }
}