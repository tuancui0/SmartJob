namespace api.DTOs.CV
{   
public class CreateCvFromTemplateRequest
    {
        public string TemplateName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public bool IsDefault { get; set; } = false;
        public CvData Data { get; set; } = new();
        /// <summary>
        /// HTML content đã được render và chỉnh sửa trực tiếp từ trình duyệt.
        /// Nếu có giá trị này, backend sẽ lưu thẳng thay vì tái tạo từ template.
        /// </summary>
        public string? HtmlContent { get; set; }
    }}