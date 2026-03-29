namespace api.DTOs.Admin
{
    public class AdminEmployerDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalJobs { get; set; }
        public int ActiveJobs { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}