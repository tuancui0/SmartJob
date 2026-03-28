namespace api.DTOs.CV
{
    public class UpdateCvContentRequest
    {
        public string FileName { get; set; } = string.Empty;
        public CvData Data { get; set; } = new();
    }
}