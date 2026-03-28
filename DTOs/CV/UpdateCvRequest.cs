namespace api.DTOs.CV
{
    public class UpdateCvRequest
    {
        public string? FileName { get; set; }
        public bool? IsDefault { get; set; }
        public string? HtmlContent { get; set; }
    }
}