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

        public AccountService(
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager,
            SignInManager<User> signInManager,
            IConfiguration configuration,
            ILogger<AccountService> logger,
            IMapper mapper,
            ApplicationDBContext context,
            IEmailService emailService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _logger = logger;
            _mapper = mapper;
            _context = context;
            _emailService = emailService;
        }

        #region Helper Methods

        private async Task EnsureRolesExist()
        {
            string[] roles = { "Admin", "Employer", "Candidate" };

            foreach (var role in roles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    await _roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        private string GenerateJwtToken(User user, IList<string> roles)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"]);

            var claims = new List<Claim>
            {
                new Claim("uid", user.Id),
                new Claim(JwtRegisteredClaimNames.Sub, user.Email),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Name, user.FullName ?? user.UserName)
            };

            // Add roles
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["Jwt:ExpireMinutes"])),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private string GenerateRefreshToken()
        {
            return Guid.NewGuid().ToString().Replace("-", "") +
                   Guid.NewGuid().ToString().Replace("-", "");
        }

        private async Task<AuthResult> GenerateAuthResult(User user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = GenerateJwtToken(user, roles);
            var refreshToken = GenerateRefreshToken();

            // Save refresh token
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _userManager.UpdateAsync(user);

            return new AuthResult
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = user,
                Roles = roles
            };
        }

        #endregion

        #region Registration

        public async Task<AuthResult> RegisterCandidateAsync(RegisterCandidateRequest request)
        {
            try
            {
                await EnsureRolesExist();

                // Check if user exists
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Email đã được sử dụng"
                    };
                }

                // Create user
                var user = new User
                {
                    UserName = request.Email,
                    Email = request.Email,
                    FullName = request.FullName,
                    PhoneNumber = request.PhoneNumber,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Tạo tài khoản thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                // Add to Candidate role
                await _userManager.AddToRoleAsync(user, "Candidate");

                // Create candidate profile
                var candidateProfile = new CandidateProfile
                {
                    UserId = user.Id,
                    DateOfBirth = request.DateOfBirth,
                    Gender = request.Gender,
                    Address = request.Address,
                    CareerObjective = request.CareerObjective,
                    ExperienceYears = request.ExperienceYears ?? 0,
                    CreatedAt = DateTime.UtcNow
                };

                _context.CandidateProfiles.Add(candidateProfile);
                await _context.SaveChangesAsync();

                // Send verification email
                await SendVerificationEmailAsync(user);

                // Generate tokens
                return await GenerateAuthResult(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng ký candidate: {Email}", request.Email);
                return new AuthResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng ký"
                };
            }
        }

        public async Task<AuthResult> RegisterEmployerAsync(RegisterEmployerRequest request)
        {
            try
            {
                await EnsureRolesExist();

                // Check if user exists
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Email đã được sử dụng"
                    };
                }

                // Create user
                var user = new User
                {
                    UserName = request.Email,
                    Email = request.Email,
                    FullName = request.FullName,
                    PhoneNumber = request.PhoneNumber,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Tạo tài khoản thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                // Add to Employer role
                await _userManager.AddToRoleAsync(user, "Employer");

                // Create employer profile
                var employer = new Employer
                {
                    UserId = user.Id,
                    CompanyName = request.CompanyName,
                    CompanyAddress = request.CompanyAddress,
                    Website = request.Website,
                    Description = request.Description,
                    TaxCode = request.TaxCode,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Employers.Add(employer);
                await _context.SaveChangesAsync();

                // Send verification email
                await SendVerificationEmailAsync(user);

                // Generate tokens
                return await GenerateAuthResult(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng ký employer: {Email}", request.Email);
                return new AuthResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng ký"
                };
            }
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
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Email hoặc mật khẩu không đúng"
                    };
                }

                // Check password
                var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);

                if (!result.Succeeded)
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Email hoặc mật khẩu không đúng"
                    };
                }

                // Check if email is confirmed (optional)
                if (!user.EmailConfirmed && _configuration.GetValue<bool>("RequireEmailConfirmation", false))
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Vui lòng xác thực email trước khi đăng nhập"
                    };
                }

                // Update last login time
                user.UpdatedAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                // Generate tokens
                return await GenerateAuthResult(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng nhập: {Email}", request.Email);
                return new AuthResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng nhập"
                };
            }
        }

        public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
        {
            try
            {
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Refresh token không hợp lệ"
                    };
                }

                var user = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken &&
                                            u.RefreshTokenExpiryTime > DateTime.UtcNow);

                if (user == null)
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Refresh token không hợp lệ hoặc đã hết hạn"
                    };
                }

                // Generate new tokens
                return await GenerateAuthResult(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi refresh token");
                return new AuthResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi làm mới token"
                };
            }
        }

        public async Task<ServiceResult> LogoutAsync(string userId, string refreshToken)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user != null)
                {
                    // Clear refresh token
                    user.RefreshToken = null;
                    user.RefreshTokenExpiryTime = null;
                    await _userManager.UpdateAsync(user);
                }

                return new ServiceResult
                {
                    Success = true,
                    Message = "Đăng xuất thành công"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng xuất user: {UserId}", userId);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng xuất"
                };
            }
        }

        #endregion

        #region Password Management

        public async Task<ServiceResult> ForgotPasswordAsync(string email)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);

                if (user == null || !user.EmailConfirmed)
                {
                    // Security best practice: always return success
                    return new ServiceResult
                    {
                        Success = true,
                        Message = "Nếu email tồn tại, bạn sẽ nhận được hướng dẫn reset mật khẩu"
                    };
                }

                // Generate reset token
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                // Encode token for URL
                var encodedToken = Uri.EscapeDataString(token);

                // Send email
                await _emailService.SendPasswordResetEmailAsync(user.Email, user.FullName, encodedToken);

                return new ServiceResult
                {
                    Success = true,
                    Message = "Đã gửi email hướng dẫn reset mật khẩu"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi forgot password: {Email}", email);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xử lý yêu cầu"
                };
            }
        }

        public async Task<ServiceResult> ResetPasswordAsync(ResetPasswordRequest request)
        {
            try
            {
                // Decode token
                var token = Uri.UnescapeDataString(request.Token);

                // Find user by token (in a real app, you might store token in database)
                // For simplicity, we'll assume token contains user info or we need another approach
                // This is a simplified implementation

                // Note: In production, you should have a better way to find user from token
                // For now, we'll return error
                return new ServiceResult
                {
                    Success = false,
                    Message = "Chức năng này cần được triển khai đầy đủ"
                };

                // Implementation example:
                // var user = await FindUserByResetTokenAsync(request.Token);
                // if (user == null) return new ServiceResult { Success = false, Message = "Token không hợp lệ" };
                // 
                // var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
                // if (!result.Succeeded) return new ServiceResult { Success = false, Message = "Reset mật khẩu thất bại", Errors = result.Errors.Select(e => e.Description).ToList() };
                // 
                // return new ServiceResult { Success = true, Message = "Reset mật khẩu thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi reset password");
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi reset mật khẩu"
                };
            }
        }

        public async Task<ServiceResult> ChangePasswordAsync(string userId, ChangePasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Người dùng không tồn tại"
                    };
                }

                // Verify current password
                var passwordValid = await _userManager.CheckPasswordAsync(user, request.CurrentPassword);
                if (!passwordValid)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Mật khẩu hiện tại không đúng"
                    };
                }

                // Change password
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

                return new ServiceResult
                {
                    Success = true,
                    Message = "Đổi mật khẩu thành công"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi mật khẩu user: {UserId}", userId);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi đổi mật khẩu"
                };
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
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Người dùng không tồn tại"
                    };
                }

                // Update user info
                if (!string.IsNullOrEmpty(request.FullName))
                    user.FullName = request.FullName;

                if (!string.IsNullOrEmpty(request.PhoneNumber))
                    user.PhoneNumber = request.PhoneNumber;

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

                // Update profile based on role
                var roles = await _userManager.GetRolesAsync(user);

                if (roles.Contains("Candidate"))
                {
                    await UpdateCandidateProfileAsync(userId, request);
                }
                else if (roles.Contains("Employer"))
                {
                    await UpdateEmployerProfileAsync(userId, request);
                }

                return new ServiceResult
                {
                    Success = true,
                    Message = "Cập nhật thông tin thành công"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật profile user: {UserId}", userId);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật thông tin"
                };
            }
        }

        private async Task UpdateCandidateProfileAsync(string userId, UpdateProfileRequest request)
        {
            var profile = await _context.CandidateProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
            {
                profile = new CandidateProfile
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.CandidateProfiles.Add(profile);
            }

            if (request.DateOfBirth.HasValue)
                profile.DateOfBirth = request.DateOfBirth.Value;

            if (!string.IsNullOrEmpty(request.Gender))
                profile.Gender = request.Gender;

            if (!string.IsNullOrEmpty(request.Address))
                profile.Address = request.Address;

            if (!string.IsNullOrEmpty(request.CareerObjective))
                profile.CareerObjective = request.CareerObjective;

            if (request.ExperienceYears.HasValue)
                profile.ExperienceYears = request.ExperienceYears.Value;

            if (!string.IsNullOrEmpty(request.AvatarUrl))
                profile.AvatarUrl = request.AvatarUrl;

            profile.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        private async Task UpdateEmployerProfileAsync(string userId, UpdateProfileRequest request)
        {
            var employer = await _context.Employers
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employer == null)
            {
                employer = new Employer
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Employers.Add(employer);
            }

            if (!string.IsNullOrEmpty(request.CompanyName))
                employer.CompanyName = request.CompanyName;

            if (!string.IsNullOrEmpty(request.CompanyAddress))
                employer.CompanyAddress = request.CompanyAddress;

            if (!string.IsNullOrEmpty(request.Website))
                employer.Website = request.Website;

            if (!string.IsNullOrEmpty(request.Description))
                employer.Description = request.Description;

            if (!string.IsNullOrEmpty(request.CompanyLogo))
                employer.CompanyLogo = request.CompanyLogo;

            if (!string.IsNullOrEmpty(request.TaxCode))
                employer.TaxCode = request.TaxCode;

            employer.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        public async Task<PagedResult<User>> GetAllUsersAsync(UserQueryParams queryParams)
        {
            try
            {
                var query = _userManager.Users.AsQueryable();

                // Filter by role
                if (!string.IsNullOrEmpty(queryParams.Role))
                {
                    var usersInRole = await _userManager.GetUsersInRoleAsync(queryParams.Role);
                    var userIds = usersInRole.Select(u => u.Id);
                    query = query.Where(u => userIds.Contains(u.Id));
                }

                // Filter by search
                if (!string.IsNullOrEmpty(queryParams.Search))
                {
                    var search = queryParams.Search.ToLower();
                    query = query.Where(u =>
                        u.Email.ToLower().Contains(search) ||
                        u.FullName.ToLower().Contains(search) ||
                        u.PhoneNumber.Contains(search));
                }

                // Filter by email confirmation
                if (queryParams.EmailConfirmed.HasValue)
                {
                    query = query.Where(u => u.EmailConfirmed == queryParams.EmailConfirmed.Value);
                }

                // Filter by date range
                if (queryParams.CreatedFrom.HasValue)
                {
                    query = query.Where(u => u.CreatedAt >= queryParams.CreatedFrom.Value);
                }

                if (queryParams.CreatedTo.HasValue)
                {
                    query = query.Where(u => u.CreatedAt <= queryParams.CreatedTo.Value);
                }

                // Order by
                query = queryParams.SortBy?.ToLower() switch
                {
                    "email" => queryParams.SortDesc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
                    "fullname" => queryParams.SortDesc ? query.OrderByDescending(u => u.FullName) : query.OrderBy(u => u.FullName),
                    "createdat" => queryParams.SortDesc ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt),
                    _ => queryParams.SortDesc ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt)
                };

                // Get total count
                var totalCount = await query.CountAsync();

                // Pagination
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
        #endregion

        #region User Management (Admin)

        public async Task<ServiceResult> UpdateUserRoleAsync(string userId, string role)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Người dùng không tồn tại"
                    };
                }

                // Get current roles
                var currentRoles = await _userManager.GetRolesAsync(user);

                // Remove all current roles
                await _userManager.RemoveFromRolesAsync(user, currentRoles);

                // Add new role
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

                // If changing to Candidate, ensure profile exists
                if (role == "Candidate" && user.CandidateProfile == null)
                {
                    var candidateProfile = new CandidateProfile
                    {
                        UserId = user.Id,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.CandidateProfiles.Add(candidateProfile);
                    await _context.SaveChangesAsync();
                }
                // If changing to Employer, ensure profile exists
                else if (role == "Employer" && user.Employer == null)
                {
                    var employer = new Employer
                    {
                        UserId = user.Id,
                        CompanyName = user.FullName + " Company",
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Employers.Add(employer);
                    await _context.SaveChangesAsync();
                }

                return new ServiceResult
                {
                    Success = true,
                    Message = "Cập nhật role thành công"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật role user: {UserId} -> {Role}", userId, role);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật role"
                };
            }
        }

        public async Task<ServiceResult> DeleteUserAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Người dùng không tồn tại"
                    };
                }

                // Delete related data first
                var candidateProfile = await _context.CandidateProfiles
                    .FirstOrDefaultAsync(p => p.UserId == userId);

                if (candidateProfile != null)
                {
                    _context.CandidateProfiles.Remove(candidateProfile);
                }

                var employer = await _context.Employers
                    .FirstOrDefaultAsync(e => e.UserId == userId);

                if (employer != null)
                {
                    _context.Employers.Remove(employer);
                }

                await _context.SaveChangesAsync();

                // Delete user
                var result = await _userManager.DeleteAsync(user);

                if (!result.Succeeded)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Xóa người dùng thất bại",
                        Errors = result.Errors.Select(e => e.Description).ToList()
                    };
                }

                return new ServiceResult
                {
                    Success = true,
                    Message = "Xóa người dùng thành công"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa user: {UserId}", userId);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xóa người dùng"
                };
            }
        }

        #endregion

        #region Email Verification

        public async Task<ServiceResult> VerifyEmailAsync(string token)
        {
            try
            {
                // Decode token
                var decodedToken = Uri.UnescapeDataString(token);

                // Note: In production, you should have a proper email verification system
                // This is a simplified implementation

                return new ServiceResult
                {
                    Success = false,
                    Message = "Chức năng này cần được triển khai đầy đủ"
                };

                // Implementation example:
                // var user = await FindUserByVerificationTokenAsync(token);
                // if (user == null) return new ServiceResult { Success = false, Message = "Token không hợp lệ" };
                // 
                // user.EmailConfirmed = true;
                // var result = await _userManager.UpdateAsync(user);
                // if (!result.Succeeded) return new ServiceResult { Success = false, Message = "Xác thực email thất bại" };
                // 
                // return new ServiceResult { Success = true, Message = "Xác thực email thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi verify email với token: {Token}", token);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xác thực email"
                };
            }
        }

        public async Task<ServiceResult> ResendVerificationEmailAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Người dùng không tồn tại"
                    };
                }

                if (user.EmailConfirmed)
                {
                    return new ServiceResult
                    {
                        Success = false,
                        Message = "Email đã được xác thực trước đó"
                    };
                }

                await SendVerificationEmailAsync(user);

                return new ServiceResult
                {
                    Success = true,
                    Message = "Đã gửi email xác thực thành công"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi resend verification email user: {UserId}", userId);
                return new ServiceResult
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi gửi email xác thực"
                };
            }
        }

        private async Task SendVerificationEmailAsync(User user)
        {
            try
            {
                // Generate verification token
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = Uri.EscapeDataString(token);

                // Send email
                await _emailService.SendVerificationEmailAsync(user.Email, user.FullName, encodedToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi verification email: {Email}", user.Email);
                // Don't throw, just log
            }
        }

        #endregion
    }
}