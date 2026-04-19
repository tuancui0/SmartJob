using Microsoft.AspNetCore.Identity;

namespace api.Models
{
    public class User : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }
        public string? EmailForgotPassword { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool HasCandidateProfile { get; set; } = false;

        // Kiểm tra tài khoản có bị khóa không (thay thế cho IsLockedOut)
        public bool IsLocked { get; set; } = false;
        // Hoặc dùng property có sẵn của Identity:
        public bool IsLockedOut => LockoutEnd > DateTimeOffset.UtcNow;

        // Vai trò chính của user
        public string? PrimaryRole { get; set; } // "Candidate", "Employer", "Admin"

        // Navigation properties
        public virtual Employer? EmployerProfile { get; set; }
        // Navigation properties
        public CandidateProfile? CandidateProfile { get; set; }
        public Employer? Employer { get; set; }
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<JobReport> JobReports { get; set; } = new List<JobReport>();
    }
}
