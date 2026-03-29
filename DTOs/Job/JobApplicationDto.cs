// api/DTOs/Job/JobApplicationDto.cs
namespace api.DTOs.Job
{
    public class JobApplicationDto
    {
        public int Id { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyLogo { get; set; } = string.Empty;
        
        // Thông tin ứng viên
        public string CandidateName { get; set; } = string.Empty;
        public string? CandidateEmail { get; set; }
        
        // Thông tin CV
        public int? CVId { get; set; }
        public string? CVFileName { get; set; }
        public string? CVFileUrl { get; set; }
        public long? CVFileSize { get; set; }
        
        // Thông tin ứng tuyển
        public string? CoverLetter { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime AppliedDate { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? Feedback { get; set; }
    }
}