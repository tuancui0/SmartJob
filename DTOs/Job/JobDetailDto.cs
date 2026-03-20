namespace api.DTOs.Job
{
    public class JobDetailDto : JobListDto
    {
        public string Description { get; set; } = string.Empty;
        public string Requirements { get; set; } = string.Empty;
        public string Benefits { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int EmployerId { get; set; }

    }
}