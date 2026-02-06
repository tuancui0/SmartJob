using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace api.Models
{
    public class SavedJob
    {
        [Key]
        public int Id { get; set; }

        public DateTime SavedDate { get; set; } = DateTime.UtcNow;

        [ForeignKey("Job")]
        public int JobId { get; set; }

        [ForeignKey("CandidateProfile")]
        public int CandidateProfileId { get; set; }

        // Navigation properties - ĐẢM BẢO CÓ 2 PROPERTIES NÀY
        public Job Job { get; set; }
        public CandidateProfile CandidateProfile { get; set; }
    }
}