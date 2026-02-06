using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Accounts
{
    public class UpdateRoleRequest
    {
        [Required(ErrorMessage = "Role là bắt buộc")]
        [RegularExpression("^(Admin|Employer|Candidate)$", ErrorMessage = "Role phải là Admin, Employer hoặc Candidate")]
        public string Role { get; set; }
    }
}