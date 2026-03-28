// api/DTOs/Job/JobApplicationDetailDto.cs
namespace api.DTOs.Job
{
    public class JobApplicationDetailDto
    {
        public int Id { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string JobLocation { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;

        // Thông tin ứng viên
        public int CandidateProfileId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public string? CandidateEmail { get; set; }
        public DateTime? CandidateDateOfBirth { get; set; }
        public string? CandidateAddress { get; set; }

        // CV
        public int? CVId { get; set; }
        public string? CVFileName { get; set; }
        public string? CVFileUrl { get; set; }
        public long? CVFileSize { get; set; }

        // Đơn ứng tuyển
        public string? CoverLetter { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime AppliedDate { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? Feedback { get; set; }
    }
}