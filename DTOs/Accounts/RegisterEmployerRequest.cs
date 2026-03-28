using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    public class RegisterEmployerRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [MinLength(6)]
        public string Password { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }
        public string CompanyLogo { get; set; }

        [Required]
        public string CompanyName { get; set; }

        [Required]
        public string CompanyAddress { get; set; }

        public string Website { get; set; }

        public string Description { get; set; }

        public string TaxCode { get; set; }
    }
}