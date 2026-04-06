using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    // api/DTOs/Accounts/VerifyEmailRequest.cs
    public class VerifyEmailRequest
    {
        [Required]
        public string UserId { get; set; } = string.Empty;
        [Required]
        public string Token { get; set; } = string.Empty;
    }
}