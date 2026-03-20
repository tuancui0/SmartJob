public class UpdateApplicationStatusDto
    {
        public string NewStatus { get; set; } = string.Empty;
        public string? Feedback { get; set; }
        public string? Note { get; set; }
    }