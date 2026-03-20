namespace api.DTOs.Job
{
    public class JobCreateDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Requirements { get; set; } = string.Empty;
        public string Benefits { get; set; } = string.Empty;
        public decimal SalaryFrom { get; set; }
        public decimal SalaryTo { get; set; }
        public string Location { get; set; } = string.Empty;
        public string JobType { get; set; } = "Full-time";
        public string ExperienceLevel { get; set; } = "Mid-level";
        public DateTime Deadline { get; set; }
        public bool IsActive { get; set; } = true;
    }
}