using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    public class VerifyEmailRequest
    {
        [Required(ErrorMessage = "Token là bắt buộc")]
        public string Token { get; set; }
    }
}