namespace api.DTOs.Job
{
    public class JobEmployerDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Active / Inactive / Expired
        public int Views { get; set; }
        public int ApplyCount { get; set; } // Số lượng ứng viên apply
        public DateTime CreatedAt { get; set; }
        public DateTime Deadline { get; set; }
    }
}