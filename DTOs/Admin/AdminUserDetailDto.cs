// DTOs/Admin/AdminUserDetailDto.cs
using api.DTOs.Accounts;

namespace api.DTOs.Admin
{
    public class AdminUserDetailDto
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public string? PhoneNumber { get; set; }
        public bool EmailConfirmed { get; set; }
        public List<string> Roles { get; set; } = new();
        public string PrimaryRole { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? LastLogin { get; set; }

        public bool IsLockedOut { get; set; }
        public DateTime? LockoutEnd { get; set; }

        // Profile
        public CandidateProfileDto? CandidateProfile { get; set; }
        public EmployerDto? EmployerProfile { get; set; }
    }
}