using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.DTOs.Accounts;
using api.DTOs.Paging;
using api.Models;

namespace api.Interfaces
{
    public interface IAccountService
    {
        // Registration
        Task<AuthResult> RegisterCandidateAsync(RegisterCandidateRequest request);  // Đổi từ ServiceResult sang AuthResult
        Task<AuthResult> RegisterEmployerAsync(RegisterEmployerRequest request);    // Đổi từ ServiceResult sang AuthResult

        // Authentication
        Task<AuthResult> LoginAsync(LoginRequest request);
        Task<AuthResult> RefreshTokenAsync(string refreshToken);
        Task<ServiceResult> LogoutAsync(string userId, string refreshToken);
        Task<AuthResult> LoginExternalAsync(ExternalLoginRequest request);

        // Password management
        Task<ServiceResult> ForgotPasswordAsync(string email);
        Task<ServiceResult> ResetPasswordAsync(ResetPasswordRequest request);
        Task<ServiceResult> ChangePasswordAsync(string userId, ChangePasswordRequest request);

        // Profile management
        Task<ServiceResult> UpdateProfileAsync(string userId, UpdateProfileRequest request);
        Task<PagedResult<User>> GetAllUsersAsync(UserQueryParams queryParams);  // Đổi từ ResultDTO<User> sang PagedResult<User>

        // User management (Admin)
        Task<ServiceResult> UpdateUserRoleAsync(string userId, string role);
        Task<ServiceResult> DeleteUserAsync(string userId);

        // Email verification
        Task<ServiceResult> VerifyEmailAsync(string userId,string token);
        Task<ServiceResult> ResendVerificationEmailAsync(string userId);
    }

    public class ServiceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public class AuthResult : ServiceResult
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public User User { get; set; }
        public IList<string> Roles { get; set; }
    }
}