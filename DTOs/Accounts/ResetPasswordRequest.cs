using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    public class ResetPasswordRequest
    {
        [Required(ErrorMessage = "Email la bat buoc")]
        [EmailAddress(ErrorMessage = "Email khong hop le")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Token la bat buoc")]
        public string Token { get; set; }

        [Required(ErrorMessage = "Mat khau moi la bat buoc")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mat khau phai tu 6 den 100 ky tu")]
        public string NewPassword { get; set; }
    }
}
