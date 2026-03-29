namespace api.DTOs.Admin
{
    public class AdminCandidateDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalCVs { get; set; }
        public int TotalApplications { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}