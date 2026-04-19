namespace api.DTOs.Admin
{
    public class AdminEmployerDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int TotalJobs { get; set; }      // Thêm dòng này
        public int ActiveJobs { get; set; }
        public int ActiveJobCount { get; set; }
        public int TotalJobPosted { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}