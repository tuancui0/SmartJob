// DTOs/Employer/CreateEmployerDto.cs
using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Employer
{
    public class CreateEmployerDto
    {
        [Required(ErrorMessage = "UserId là bắt buộc")]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên công ty là bắt buộc")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Tên công ty từ 2 đến 150 ký tự")]
        public string CompanyName { get; set; } = string.Empty;

        [Url(ErrorMessage = "Logo URL không hợp lệ")]
        public string? CompanyLogo { get; set; }

        [StringLength(200, ErrorMessage = "Địa chỉ công ty không được vượt quá 200 ký tự")]
        public string? CompanyAddress { get; set; }

        [Url(ErrorMessage = "Website không hợp lệ")]
        public string? Website { get; set; }

        public string? Description { get; set; }

        [StringLength(20, ErrorMessage = "Mã số thuế không được vượt quá 20 ký tự")]
        public string? TaxCode { get; set; }
    }
}