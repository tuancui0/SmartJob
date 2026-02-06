namespace api.DTOs.Accounts
{
    public class EmployerDto
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string CompanyName { get; set; }
        public string CompanyLogo { get; set; }
        public string CompanyAddress { get; set; }
        public string Website { get; set; }
        public string Description { get; set; }
        public string TaxCode { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        
        // Stats
        public int TotalJobs { get; set; }
        public int TotalApplications { get; set; }
    }
}