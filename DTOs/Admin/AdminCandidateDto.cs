namespace api.DTOs.Admin
{
    public class AdminCandidateDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int AppliedJobCount { get; set; }
        public int SavedJobCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}