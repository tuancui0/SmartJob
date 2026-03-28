namespace api.DTOs.CV
{   
public class CreateCvFromTemplateRequest
    {
        public string TemplateName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public bool IsDefault { get; set; } = false;
        public CvData Data { get; set; } = new();
    }}