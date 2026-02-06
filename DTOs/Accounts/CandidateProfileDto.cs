namespace api.DTOs.Accounts
{
    public class CandidateProfileDto
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Address { get; set; }
        public string CareerObjective { get; set; }
        public int ExperienceYears { get; set; }
        public string AvatarUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        
        // Stats
        public int TotalCVs { get; set; }
        public int TotalApplications { get; set; }
    }
}