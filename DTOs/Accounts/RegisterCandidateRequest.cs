using System;
using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    public class RegisterCandidateRequest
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

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        public string Gender { get; set; }

        public string Address { get; set; }

        public string CareerObjective { get; set; }

        public int? ExperienceYears { get; set; }
    }
}