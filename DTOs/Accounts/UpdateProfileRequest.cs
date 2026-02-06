using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    public class UpdateProfileRequest
    {
        [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự")]
        public string FullName { get; set; }

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string PhoneNumber { get; set; }
        
        // For candidate
        public DateTime? DateOfBirth { get; set; }
        
        [StringLength(10, ErrorMessage = "Giới tính không quá 10 ký tự")]
        public string Gender { get; set; }
        
        [StringLength(500, ErrorMessage = "Địa chỉ không quá 500 ký tự")]
        public string Address { get; set; }
        
        [StringLength(1000, ErrorMessage = "Mục tiêu nghề nghiệp không quá 1000 ký tự")]
        public string CareerObjective { get; set; }
        
        [Range(0, 50, ErrorMessage = "Số năm kinh nghiệm từ 0 đến 50")]
        public int? ExperienceYears { get; set; }
        
        [Url(ErrorMessage = "URL avatar không hợp lệ")]
        public string AvatarUrl { get; set; }
        
        // For employer
        [StringLength(200, ErrorMessage = "Tên công ty không quá 200 ký tự")]
        public string CompanyName { get; set; }
        
        [StringLength(500, ErrorMessage = "Địa chỉ công ty không quá 500 ký tự")]
        public string CompanyAddress { get; set; }
        
        [Url(ErrorMessage = "Website không hợp lệ")]
        public string Website { get; set; }
        
        [StringLength(2000, ErrorMessage = "Mô tả không quá 2000 ký tự")]
        public string Description { get; set; }
        
        [Url(ErrorMessage = "URL logo không hợp lệ")]
        public string CompanyLogo { get; set; }
        
        [StringLength(50, ErrorMessage = "Mã số thuế không quá 50 ký tự")]
        public string TaxCode { get; set; }
    }
}