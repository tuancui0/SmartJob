using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using AutoMapper;
using api.Models;
using api.Interfaces;
using api.DTOs.Accounts;
using api.DTOs.Paging;
using api.Data;
using Microsoft.Data.SqlClient;
namespace api.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AccountService> _logger;
        private readonly IMapper _mapper;
        private readonly ApplicationDBContext _context;
        private readonly IEmailService _emailService;
private readonly HttpClient _httpClient;
        public AccountService(
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager,
            SignInManager<User> signInManager,
            IConfiguration configuration,
            ILogger<AccountService> logger,
            IMapper mapper,
            ApplicationDBContext context,
            IEmailService emailService,
            HttpClient httpClient)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _logger = logger;
            _mapper = mapper;
            _context = context;
            _emailService = emailService;
            _httpClient = httpClient;
        }

        #region Helper Methods

        private async Task EnsureRolesExist()
        {
            string[] roles = { "Admin", "Employer", "Candidate" };
            foreach (var role in roles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    var result = await _roleManager.CreateAsync(new IdentityRole(role));
                    if (!result.Succeeded)
                    {
                        _logger.LogError("Không thể tạo role {Role}: {Errors}", role,
                            string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
            }
        }

        private string GenerateJwtToken(User user, IList<string> roles)
        {
            // Lấy profile ID dựa trên role
            string? profileId = null;
            string? employerId = null;
            string? candidateId = null;

            try
            {
                if (roles.Contains("Candidate"))
                {
                    var candidateProfile = _context.CandidateProfiles
                        .AsNoTracking()
                        .FirstOrDefault(p => p.UserId == user.Id);

                    profileId = candidateProfile?.Id.ToString();
                    candidateId = candidateProfile?.Id.ToString(); // Thêm riêng cho Candidate
                }
                else if (roles.Contains("Employer"))
                {
                    var employer = _context.Employers
                        .AsNoTracking()
                        .FirstOrDefault(e => e.UserId == user.Id);

                    profileId = employer?.Id.ToString();
                    employerId = employer?.Id.ToString(); // Thêm riêng cho Employer
                }
                else if (roles.Contains("Admin"))
                {
                    // Admin không cần profile ID riêng
                    profileId = null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể lấy profile ID cho user {UserId} ({Email}) với roles {Roles}",
                    user.Id, user.Email, string.Join(", ", roles));
            }

            // Kiểm tra SigningKey
            var keyStr = _configuration["Jwt:SigningKey"];
            if (string.IsNullOrEmpty(keyStr))
            {
                _logger.LogCritical("Jwt:SigningKey không được cấu hình trong appsettings");
                throw new InvalidOperationException("Jwt:SigningKey không được cấu hình");
            }

            var key = Encoding.ASCII.GetBytes(keyStr);

            // Tạo claims
            var claims = new List<Claim>
        {
            new Claim("uid", user.Id),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new Claim(JwtRegisteredClaimNames.Name, user.FullName ?? user.UserName ?? ""),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

            // Thêm claim profile ID chung
            if (!string.IsNullOrEmpty(profileId))
            {
                claims.Add(new Claim("ProfileId", profileId));
            }

            // THÊM CLAIM RIÊNG THEO ROLE
            if (!string.IsNullOrEmpty(employerId))
            {
                claims.Add(new Claim("EmployerId", employerId)); // QUAN TRỌNG: Thêm EmployerId
                _logger.LogInformation("Added EmployerId claim: {EmployerId}", employerId);
            }

            if (!string.IsNullOrEmpty(candidateId))
            {
                claims.Add(new Claim("CandidateProfileId", candidateId));
            }

            // Thêm tất cả roles
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // Log tất cả claims để debug
            _logger.LogInformation("Claims created for user {UserId}: {Claims}",
                user.Id, string.Join(", ", claims.Select(c => $"{c.Type}={c.Value}")));

            // Tạo token descriptor
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["Jwt:ExpireMinutes"] ?? "60")),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }

        private string GenerateRefreshToken()
        {
            return Guid.NewGuid().ToString().Replace("-", "") + Guid.NewGuid().ToString().Replace("-", "");
        }

        private async Task<AuthResult> GenerateAuthResult(User user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = GenerateJwtToken(user, roles);
            var refreshToken = GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                _logger.LogWarning("Cập nhật refresh token thất bại cho user {Id}: {Errors}",
                    user.Id, string.Join(", ", updateResult.Errors.Select(e => e.Description)));
            }

            return new AuthResult
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = user,
                Roles = roles
            };
        }

        private async Task SendVerificationEmailAsync(User user)
        {
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = Uri.EscapeDataString(token);
                await _emailService.SendVerificationEmailAsync(user.Email, user.FullName, encodedToken, user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gửi verification email thất bại cho {Email} (UserId: {Id})", user.Email, user.Id);
                // Không throw để không ảnh hưởng quá trình đăng ký
            }
        }

        #endregion

        #region Registration

        public async Task<AuthResult> RegisterCandidateAsync(RegisterCandidateRequest request)
        {
            await EnsureRolesExist();

            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
            {
                return new AuthResult { Success = false, Message = "Email đã được sử dụng" };
            }

            var user = new User
            {
                UserName = request.Email,
                Email = request.Email,
                FullName = request.FullName,
                PhoneNumber = request.PhoneNumber,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Tạo tài khoản thất bại",
                    Errors = createResult.Errors.Select(e => e.Description).ToList()
                };
            }

            var addRoleResult = await _userManager.AddToRoleAsync(user, "Candidate");
            if (!addRoleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return new AuthResult
                {
                    Success = false,
                    Message = "Gán role Candidate thất bại",
                    Errors = addRoleResult.Errors.Select(e => e.Description).ToList()
                };
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _logger.LogInformation("Creating CandidateProfile for user {UserId}", user.Id);

                var profile = new CandidateProfile
                {
                    UserId = user.Id,
                    DateOfBirth = request.DateOfBirth,
                    Gender = request.Gender,
                    Address = request.Address,
                    CareerObjective = request.CareerObjective,
                    ExperienceYears = request.ExperienceYears ?? 0,
                    CreatedAt = DateTime.UtcNow
                };

                _context.CandidateProfiles.Add(profile);

                var saveResult = await _context.SaveChangesAsync();
                _logger.LogInformation("SaveChangesAsync returned {SaveResult}", saveResult);

                await transaction.CommitAsync();
                _logger.LogInformation("Transaction committed successfully");
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();
                await _userManager.DeleteAsync(user);

                _logger.LogError(ex, "DbUpdateException khi lưu CandidateProfile cho user {Id} ({Email})", user.Id, request.Email);

                // Log chi tiết inner exception
                if (ex.InnerException != null)
                {
                    _logger.LogError("Inner exception: {Message}", ex.InnerException.Message);

                    if (ex.InnerException is SqlException sqlEx)
                    {
                        _logger.LogError("SQL Error Number: {Number}, State: {State}", sqlEx.Number, sqlEx.State);
                    }
                }

                return new AuthResult
                {
                    Success = false,
                    Message = "Lưu hồ sơ ứng viên thất bại",
                    Errors = new List<string> { ex.Message, ex.InnerException?.Message ?? "" }
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                await _userManager.DeleteAsync(user);

                _logger.LogError(ex, "Lỗi lưu CandidateProfile cho user {Id} ({Email})", user.Id, request.Email);

                return new AuthResult
                {
                    Success = false,
                    Message = "Lưu hồ sơ ứng viên thất bại",
                    Errors = new List<string> { ex.Message }
                };
            }

            try { await SendVerificationEmailAsync(user); }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gửi email xác thực thất bại cho {Email}", user.Email);
            }

            return await GenerateAuthResult(user);
        }

        public async Task<AuthResult> RegisterEmployerAsync(RegisterEmployerRequest request)
        {
            await EnsureRolesExist();

            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
            {
                return new AuthResult { Success = false, Message = "Email đã được sử dụng" };
            }

            var user = new User
            {
                UserName = request.Email,
                Email = request.Email,
                FullName = request.FullName,
                PhoneNumber = request.PhoneNumber,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Tạo tài khoản thất bại",
                    Errors = createResult.Errors.Select(e => e.Description).ToList()
                };
            }

            var addRoleResult = await _userManager.AddToRoleAsync(user, "Employer");
            if (!addRoleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return new AuthResult
                {
                    Success = false,
                    Message = "Gán role Employer thất bại",
                    Errors = addRoleResult.Errors.Select(e => e.Description).ToList()
                };
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var employer = new Employer
                {
                    UserId = user.Id,
                    CompanyName = request.CompanyName,
                    CompanyAddress = request.CompanyAddress,
                    CompanyLogo = request.CompanyLogo,
                    Website = request.Website,
                    Description = request.Description,
                    TaxCode = request.TaxCode,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Employers.Add(employer);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                await _userManager.DeleteAsync(user);
                _logger.LogError(ex, "Lỗi lưu Employer profile cho user {Id} ({Email})", user.Id, request.Email);
                return new AuthResult
                {
                    Success = false,
                    Message = "Lưu hồ sơ nhà tuyển dụng thất bại",
                    Errors = new List<string> { ex.Message }
                };
            }

            try { await SendVerificationEmailAsync(user); }
            catch { /* log đã có */ }

            return await GenerateAuthResult(user);
        }

        #endregion

        #region Authentication

        public async Task<AuthResult> LoginAsync(LoginRequest request)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user == null)
                {
                    return new AuthResult { Success = false, Message = "Email hoặc mật khẩu không đúng" };
                }

                var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
                if (!signInResult.Succeeded)
                {
                    return new AuthResult { Success = false, Message = "Email hoặc mật khẩu không đúng" };
                }

                if (!user.EmailConfirmed && _configuration.GetValue<bool>("RequireEmailConfirmation", false))
                {
                    return new AuthResult { Success = false, Message = "Vui lòng xác thực email trước khi đăng nhập" };
                }

                user.UpdatedAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                return await GenerateAuthResult(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng nhập: {Email} - {Message}", request.Email, ex.Message);
                return new AuthResult { Success = false, Message = "Có lỗi xảy ra khi đăng nhập" };
            }
        }

        public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
        {
            try
            {
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return new AuthResult { Success = false, Message = "Refresh token không hợp lệ" };
                }

                var user = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken && u.RefreshTokenExpiryTime > DateTime.UtcNow);

                if (user == null)
                {
                    return new AuthResult { Success = false, Message = "Refresh token không hợp lệ hoặc đã hết hạn" };
                }

                return await GenerateAuthResult(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi refresh token: {Token}", refreshToken);
                return new AuthResult { Success = false, Message = "Có lỗi xảy ra khi làm mới token" };
            }
        }

        public async Task<ServiceResult> LogoutAsync(string userId, string refreshToken)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    user.RefreshToken = null;
                    user.RefreshTokenExpiryTime = null;
                    await _userManager.UpdateAsync(user);
                }

                return new ServiceResult { Success = true, Message = "Đăng xuất thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng xuất user: {UserId}", userId);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra khi đăng xuất" };
            }
        }
public async Task<AuthResult> LoginExternalAsync(ExternalLoginRequest request)
{
    var user = await _userManager.FindByEmailAsync(request.Email);
    
    if (user == null)
    {
        // Tạo UserName nếu chưa có
        var userName = request.UserName;
        if (string.IsNullOrEmpty(userName))
        {
            userName = request.Email.Split('@')[0];
        }
        
        // Đảm bảo UserName là duy nhất
        var uniqueUserName = userName;
        var counter = 1;
        while (await _userManager.FindByNameAsync(uniqueUserName) != null)
        {
            uniqueUserName = $"{userName}{counter}";
            counter++;
        }
        
        // Tạo user mới
        user = new User
        {
            UserName = uniqueUserName,
            Email = request.Email,
            FullName = request.FullName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };
        
        var createResult = await _userManager.CreateAsync(user);
        if (!createResult.Succeeded)
        {
            return new AuthResult { Success = false, Message = "Tạo user thất bại" };
        }
        
        // Gán role
        var roleToAssign = request.Role == "Employer" ? "Employer" : "Candidate";
        await _userManager.AddToRoleAsync(user, roleToAssign);
        
        // Tạo profile
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            if (roleToAssign == "Candidate")
            {
                var profile = new CandidateProfile
                {
                    UserId = user.Id,
                    CreatedAt = DateTime.UtcNow
                };
                _context.CandidateProfiles.Add(profile);
            }
            else if (roleToAssign == "Employer")
            {
                var employer = new Employer
                {
                    UserId = user.Id,
                    CompanyName = request.FullName + "'s Company",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Employers.Add(employer);
            }
            
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error creating profile for external login user");
            return new AuthResult { Success = false, Message = "Tạo profile thất bại" };
        }
    }
    else
    {
        // User đã tồn tại - cập nhật thông tin nếu cần
        if (string.IsNullOrEmpty(user.FullName) && !string.IsNullOrEmpty(request.FullName))
        {
            user.FullName = request.FullName;
            await _userManager.UpdateAsync(user);
        }
    }
    
    return await GenerateAuthResult(user);
}
        #endregion

        #region Password Management

        public async Task<ServiceResult> ForgotPasswordAsync(string email)
        {
            try
            {
                _logger.LogInformation("ForgotPasswordAsync called for email: {Email}", email);
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null || !user.EmailConfirmed)
                {
                    // Bảo mật: luôn trả success
                    _logger.LogInformation("User not found or email not confirmed: {Email}", email);
                    return new ServiceResult { Success = true, Message = "Nếu email tồn tại, bạn sẽ nhận được hướng dẫn reset mật khẩu" };
                }

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                _logger.LogInformation("Generated password reset token for {Email}: {Token}", email, token);

                var emailResult = await _emailService.SendPasswordResetEmailAsync(user.Email, user.FullName ?? user.Email, token);
                if (!emailResult)
                {
                    _logger.LogError("Failed to send password reset email to {Email}", email);
                    return new ServiceResult { Success = false, Message = "Không thể gửi email reset mật khẩu, vui lòng thử lại sau" };
                }

                _logger.LogInformation("Password reset email sent successfully to {Email}", email);
                return new ServiceResult { Success = true, Message = "Nếu email tồn tại, bạn sẽ nhận được hướng dẫn reset mật khẩu" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ForgotPasswordAsync for email: {Email}", email);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra, vui lòng thử lại sau" };
            }
        }

        public async Task<ServiceResult> ResetPasswordAsync(ResetPasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user == null)
                {
                    // Bảo mật: không tiết lộ user có tồn tại hay không
                    return new ServiceResult { Success = false, Message = "Thông tin không hợp lệ" };
                }

                var decodedToken = Uri.UnescapeDataString(request.Token);
                var result = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
                if (!result.Succeeded)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Đặt lại mật khẩu thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                // Xóa refresh token cũ để đăng xuất các phiên khác
                user.RefreshToken = null;
                user.RefreshTokenExpiryTime = null;
                await _userManager.UpdateAsync(user);

                return new ServiceResult { Success = true, Message = "Đặt lại mật khẩu thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi reset password cho email: {Email}", request.Email);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra" };
            }
        }

        public async Task<ServiceResult> ChangePasswordAsync(string userId, ChangePasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ServiceResult { Success = false, Message = "Người dùng không tồn tại" };
                }

                var passwordValid = await _userManager.CheckPasswordAsync(user, request.CurrentPassword);
                if (!passwordValid)
                {
                    return new ServiceResult { Success = false, Message = "Mật khẩu hiện tại không đúng" };
                }

                var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
                if (!result.Succeeded)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Đổi mật khẩu thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                return new ServiceResult { Success = true, Message = "Đổi mật khẩu thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi mật khẩu user: {UserId}", userId);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra khi đổi mật khẩu" };
            }
        }

        #endregion

        #region Profile Management

        public async Task<ServiceResult> UpdateProfileAsync(string userId, UpdateProfileRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ServiceResult { Success = false, Message = "Người dùng không tồn tại" };
                }

                if (!string.IsNullOrEmpty(request.FullName)) user.FullName = request.FullName;
                if (!string.IsNullOrEmpty(request.PhoneNumber)) user.PhoneNumber = request.PhoneNumber;
                user.UpdatedAt = DateTime.UtcNow;

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Cập nhật thông tin thất bại",
                        Errors = updateResult.Errors.Select(e => e.Description).ToList()
                    };
                }

                var roles = await _userManager.GetRolesAsync(user);

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (roles.Contains("Candidate"))
                    {
                        await UpdateCandidateProfileAsync(userId, request);
                    }
                    else if (roles.Contains("Employer"))
                    {
                        await UpdateEmployerProfileAsync(userId, request);
                    }

                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Lỗi cập nhật profile cho user {UserId}", userId);
                    return new ServiceResult { Success = false, Message = "Cập nhật profile thất bại" };
                }

                return new ServiceResult { Success = true, Message = "Cập nhật thông tin thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật profile user: {UserId}", userId);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra khi cập nhật thông tin" };
            }
        }

        private async Task UpdateCandidateProfileAsync(string userId, UpdateProfileRequest request)
        {
            var profile = await _context.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
            {
                profile = new CandidateProfile { UserId = userId, CreatedAt = DateTime.UtcNow };
                _context.CandidateProfiles.Add(profile);
            }

            if (request.DateOfBirth.HasValue) profile.DateOfBirth = request.DateOfBirth.Value;
            if (!string.IsNullOrEmpty(request.Gender)) profile.Gender = request.Gender;
            if (!string.IsNullOrEmpty(request.Address)) profile.Address = request.Address;
            if (!string.IsNullOrEmpty(request.CareerObjective)) profile.CareerObjective = request.CareerObjective;
            if (request.ExperienceYears.HasValue) profile.ExperienceYears = request.ExperienceYears.Value;
            if (!string.IsNullOrEmpty(request.AvatarUrl)) profile.AvatarUrl = request.AvatarUrl;

            profile.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        private async Task UpdateEmployerProfileAsync(string userId, UpdateProfileRequest request)
        {
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.UserId == userId);
            if (employer == null)
            {
                employer = new Employer { UserId = userId, CreatedAt = DateTime.UtcNow };
                _context.Employers.Add(employer);
            }

            if (!string.IsNullOrEmpty(request.CompanyName)) employer.CompanyName = request.CompanyName;
            if (!string.IsNullOrEmpty(request.CompanyAddress)) employer.CompanyAddress = request.CompanyAddress;
            if (!string.IsNullOrEmpty(request.Website)) employer.Website = request.Website;
            if (!string.IsNullOrEmpty(request.Description)) employer.Description = request.Description;
            if (!string.IsNullOrEmpty(request.CompanyLogo)) employer.CompanyLogo = request.CompanyLogo;
            if (!string.IsNullOrEmpty(request.TaxCode)) employer.TaxCode = request.TaxCode;

            employer.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        #endregion

        #region User Management (Admin)

        public async Task<PagedResult<User>> GetAllUsersAsync(UserQueryParams queryParams)
        {
            try
            {
                var query = _userManager.Users.AsQueryable();

                if (!string.IsNullOrEmpty(queryParams.Role))
                {
                    var usersInRole = await _userManager.GetUsersInRoleAsync(queryParams.Role);
                    var userIds = usersInRole.Select(u => u.Id);
                    query = query.Where(u => userIds.Contains(u.Id));
                }

                if (!string.IsNullOrEmpty(queryParams.Search))
                {
                    var search = queryParams.Search.ToLower();
                    query = query.Where(u =>
                        (u.Email ?? "").ToLower().Contains(search) ||
                        (u.FullName ?? "").ToLower().Contains(search) ||
                        (u.PhoneNumber ?? "").Contains(search));
                }

                if (queryParams.EmailConfirmed.HasValue)
                    query = query.Where(u => u.EmailConfirmed == queryParams.EmailConfirmed.Value);

                if (queryParams.CreatedFrom.HasValue)
                    query = query.Where(u => u.CreatedAt >= queryParams.CreatedFrom.Value);

                if (queryParams.CreatedTo.HasValue)
                    query = query.Where(u => u.CreatedAt <= queryParams.CreatedTo.Value);

                query = queryParams.SortBy?.ToLower() switch
                {
                    "email" => queryParams.SortDesc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
                    "fullname" => queryParams.SortDesc ? query.OrderByDescending(u => u.FullName) : query.OrderBy(u => u.FullName),
                    "createdat" => queryParams.SortDesc ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt),
                    _ => queryParams.SortDesc ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt)
                };

                var totalCount = await query.CountAsync();
                var users = await query
                    .Skip((queryParams.Page - 1) * queryParams.PageSize)
                    .Take(queryParams.PageSize)
                    .ToListAsync();

                return new PagedResult<User>
                {
                    Items = users,
                    TotalCount = totalCount,
                    Page = queryParams.Page,
                    PageSize = queryParams.PageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách users");
                return new PagedResult<User>
                {
                    Items = new List<User>(),
                    TotalCount = 0,
                    Page = queryParams.Page,
                    PageSize = queryParams.PageSize
                };
            }
        }

        public async Task<ServiceResult> UpdateUserRoleAsync(string userId, string role)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ServiceResult { Success = false, Message = "Người dùng không tồn tại" };
                }

                var currentRoles = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, currentRoles);

                var result = await _userManager.AddToRoleAsync(user, role);
                if (!result.Succeeded)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Cập nhật role thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (role == "Candidate" && user.CandidateProfile == null)
                    {
                        var profile = new CandidateProfile { UserId = user.Id, CreatedAt = DateTime.UtcNow };
                        _context.CandidateProfiles.Add(profile);
                    }
                    else if (role == "Employer" && user.Employer == null)
                    {
                        var employer = new Employer
                        {
                            UserId = user.Id,
                            CompanyName = user.FullName + " Company",
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Employers.Add(employer);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                return new ServiceResult { Success = true, Message = "Cập nhật role thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật role user: {UserId} -> {Role}", userId, role);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra khi cập nhật role" };
            }
        }

        public async Task<ServiceResult> DeleteUserAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ServiceResult { Success = false, Message = "Người dùng không tồn tại" };
                }

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var candidate = await _context.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
                    if (candidate != null) _context.CandidateProfiles.Remove(candidate);

                    var employer = await _context.Employers.FirstOrDefaultAsync(e => e.UserId == userId);
                    if (employer != null) _context.Employers.Remove(employer);

                    await _context.SaveChangesAsync();

                    var deleteResult = await _userManager.DeleteAsync(user);
                    if (!deleteResult.Succeeded)
                    {
                        return new ServiceResult
                        {
                            Success = false,
                            Message = "Xóa người dùng thất bại",
                            Errors = deleteResult.Errors.Select(e => e.Description).ToList()
                        };
                    }

                    await transaction.CommitAsync();
                    return new ServiceResult { Success = true, Message = "Xóa người dùng thành công" };
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa user: {UserId}", userId);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra khi xóa người dùng" };
            }
        }

        #endregion

        #region Email Verification

        public async Task<ServiceResult> VerifyEmailAsync(string userId, string token)
        {
            try
            {
                _logger.LogInformation($"Raw token from query: {token}");
                var decodedToken = Uri.UnescapeDataString(token);
                _logger.LogInformation($"Decoded token: {decodedToken}");

                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return new ServiceResult { Success = false, Message = "Người dùng không tồn tại" };

                if (user.EmailConfirmed)
                    return new ServiceResult { Success = false, Message = "Email đã được xác thực trước đó" };

                var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
                if (!result.Succeeded)
                {
                    // Log chi tiết lỗi
                    foreach (var error in result.Errors)
                    {
                        _logger.LogError($"ConfirmEmail error: {error.Code} - {error.Description}");
                    }
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Xác thực email thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                return new ServiceResult { Success = true, Message = "Xác thực email thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xác thực email cho userId: {UserId}", userId);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra" };
            }
        }
        public async Task<ServiceResult> ResendVerificationEmailAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ServiceResult { Success = false, Message = "Người dùng không tồn tại" };
                }

                if (user.EmailConfirmed)
                {
                    return new ServiceResult { Success = false, Message = "Email đã được xác thực trước đó" };
                }

                await SendVerificationEmailAsync(user);

                return new ServiceResult { Success = true, Message = "Đã gửi email xác thực thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi resend verification email user: {UserId}", userId);
                return new ServiceResult { Success = false, Message = "Có lỗi xảy ra khi gửi email xác thực" };
            }
        }

        #endregion
    }
}
