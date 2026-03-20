namespace api.DTOs.Job
{
    public class JobApplicationDto
    {
        public int Id { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Reviewed, Interviewed, Accepted, Rejected...
        public DateTime AppliedDate { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? Feedback { get; set; }
        // Optional: public double? MatchScore { get; set; } // nếu có AI
    }
}