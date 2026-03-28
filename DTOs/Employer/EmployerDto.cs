// DTOs/Employer/EmployerDto.cs
namespace api.DTOs.Employer
{
    public class EmployerDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string? CompanyLogo { get; set; }
        public string? CompanyAddress { get; set; }
        public string? Website { get; set; }
        public string? Industry { get; set; }
        public int Size { get; set; }
        public string? Description { get; set; }
        public string? TaxCode { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int TotalJobs { get; set; }

    }
}