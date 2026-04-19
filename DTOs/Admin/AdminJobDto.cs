// DTOs/Admin/AdminJobDto.cs
namespace api.DTOs.Admin
{
    public class AdminJobDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string EmployerId { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Pending, Approved, Rejected
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectedReason { get; set; }
        public int ApplicationCount { get; set; }
        public int ReportCount { get; set; }
    }
}