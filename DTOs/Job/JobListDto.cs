namespace api.DTOs.Job
{
    public class JobListDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string? CompanyLogo { get; set; }
        public decimal? SalaryFrom { get; set; }
        public decimal? SalaryTo { get; set; }
        public string Location { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;          // Full-time, Part-time, Remote...
        public string ExperienceLevel { get; set; } = string.Empty; // Entry, Mid, Senior...
        public DateTime Deadline { get; set; }
        public int Views { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsSaved { get; set; } = false;
    }
}