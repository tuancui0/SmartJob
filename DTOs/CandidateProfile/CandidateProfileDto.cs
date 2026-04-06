// DTOs/CandidateProfileDto.cs
using System.ComponentModel.DataAnnotations;

namespace api.DTOs.CandidateProfile
{
    public class CandidateProfileDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? PreferredLocation { get; set; }
        public string? PreferredJobType { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? CareerObjective { get; set; }
        public int ExperienceYears { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateCandidateProfileDto
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [StringLength(100)]
        public string? FullName { get; set; }

        [StringLength(100)]
        public string? PreferredLocation { get; set; }

        [StringLength(50)]
        public string? PreferredJobType { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [StringLength(20)]
        public string? Gender { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        public string? CareerObjective { get; set; }

        [Range(0, 50)]
        public int ExperienceYears { get; set; } = 0;

        [Url(ErrorMessage = "Avatar URL không hợp lệ")]
        public string? AvatarUrl { get; set; }
    }

    public class UpdateCandidateProfileDto
    {
        [StringLength(100)]
        public string? FullName { get; set; }

        [StringLength(100)]
        public string? PreferredLocation { get; set; }

        [StringLength(50)]
        public string? PreferredJobType { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [StringLength(20)]
        public string? Gender { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        public string? CareerObjective { get; set; }

        [Range(0, 50)]
        public int? ExperienceYears { get; set; }

        // [Url(ErrorMessage = "Avatar URL không hợp lệ")]
        public string? AvatarUrl { get; set; }
    }
}