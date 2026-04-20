using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using api.DTOs.Accounts;
using api.Helpers;
using api.Interfaces;
using api.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using System.Text.Json;
namespace api.Controllers
{
    [Route("api/account")]
    [ApiController]
    [ServiceFilter(typeof(FormatResponseFilter))]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<AccountController> _logger;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;

        public AccountController(
            IAccountService accountService,
            UserManager<User> userManager,
            ILogger<AccountController> logger,
            IMapper mapper,
            IConfiguration configuration)
        {
            _accountService = accountService;
            _userManager = userManager;
            _logger = logger;
            _mapper = mapper;
            _configuration = configuration;
        }

        private string GetCurrentUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("uid")?.Value
            ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new ErrorException("Không xác thực được người dùng", StatusCodes.Status401Unauthorized);

        private void SetRefreshTokenCookie(string refreshToken)
        {
            var isProduction = _configuration.GetValue<bool>("IsProduction", false);

            Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = isProduction,
                SameSite = isProduction ? SameSiteMode.Strict : SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7),
                Path = "/"
            });
        }

        private object BuildUserResponse(User user, IList<string> roles, bool isAdminView = false)
        {
            var baseInfo = new
            {
                Id = user.Id,
                Email = user.Email,
                UserName = user.UserName,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                Roles = roles,
                PrimaryRole = DeterminePrimaryRole(roles),
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };

            if (isAdminView)
            {
                return new
                {
                    baseInfo,
                    HasCandidateProfile = user.CandidateProfile != null,
                    HasEmployerProfile = user.Employer != null,
                    LastLogin = user.RefreshTokenExpiryTime
                };
            }

            var primaryRole = DeterminePrimaryRole(roles);

            object profile = primaryRole switch
            {
                "Candidate" when user.CandidateProfile != null => _mapper.Map<CandidateProfileDto>(user.CandidateProfile),
                "Employer" when user.Employer != null => _mapper.Map<EmployerDto>(user.Employer),
                "Admin" => user.CandidateProfile != null
                    ? _mapper.Map<CandidateProfileDto>(user.CandidateProfile)
                    : user.Employer != null
                        ? _mapper.Map<EmployerDto>(user.Employer)
                        : null,
                _ => null
            };

            return new { baseInfo, Profile = profile };
        }

        private static string DeterminePrimaryRole(IList<string> roles)
        {
            if (roles.Contains("Admin")) return "Admin";
            if (roles.Contains("Employer")) return "Employer";
            if (roles.Contains("Candidate")) return "Candidate";
            return "User";
        }

        // Test
        [HttpGet("test")]
        [AllowAnonymous]
        public IActionResult Test() => Ok(new { Message = "Test successful" });

        // Register Candidate
        [HttpPost("register/candidate")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterCandidate([FromBody] RegisterCandidateRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _accountService.RegisterCandidateAsync(request);
            if (!result.Success) return BadRequest(result);

            SetRefreshTokenCookie(result.RefreshToken);
            return Ok(new
            {
                result.AccessToken,
                result.RefreshToken,
                User = BuildUserResponse(result.User, result.Roles)
            });
        }

        // Register Employer
        [HttpPost("register/employer")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterEmployer([FromBody] RegisterEmployerRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _accountService.RegisterEmployerAsync(request);
            if (!result.Success) return BadRequest(result);

            SetRefreshTokenCookie(result.RefreshToken);
            return Ok(new
            {
                result.AccessToken,
                result.RefreshToken,
                User = BuildUserResponse(result.User, result.Roles)
            });
        }

        // Login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _accountService.LoginAsync(request);
            if (!result.Success) return Unauthorized(result.Message ?? "Thông tin đăng nhập không đúng");

            SetRefreshTokenCookie(result.RefreshToken);
            return Ok(new
            {
                result.AccessToken,
                result.RefreshToken,
                User = BuildUserResponse(result.User, result.Roles)
            });
        }

        // External Login - Google/Facebook
        // External Login - Thêm tham số role
[HttpGet("external-login")]
[AllowAnonymous]
public IActionResult ExternalLogin(string provider, string? returnUrl = null, string? role = null)
{
    // Lưu role và returnUrl vào session hoặc query string
    var redirectUrl = Url.Action("ExternalLoginCallback", "Account", new { returnUrl, role });
    var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
    
    // Lưu role vào items để truyền qua callback
    properties.Items["LoginRole"] = role ?? "Candidate";
    
    return Challenge(properties, provider);
}

[HttpGet("external-login-callback")]
[AllowAnonymous]
public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? role = null)
{
    var result = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
    
    if (!result.Succeeded)
    {
        _logger.LogError("External authentication failed: {FailureMessage}", result.Failure?.Message);
        return RedirectToPage("/Account/Login", new { ErrorMessage = "Lỗi xác thực từ Google" });
    }

    // Lấy role
    string? selectedRole = role;
    if (string.IsNullOrEmpty(selectedRole) && result.Properties?.Items != null)
    {
        result.Properties.Items.TryGetValue("LoginRole", out selectedRole);
    }
    selectedRole ??= "Candidate";
    
    // Lấy thông tin từ Google
    var email = result.Principal.FindFirstValue(ClaimTypes.Email);
    var fullName = result.Principal.FindFirstValue(ClaimTypes.Name);
    var googleName = result.Principal.FindFirstValue(ClaimTypes.GivenName);
    var googleSurname = result.Principal.FindFirstValue(ClaimTypes.Surname);
    
    // Tạo UserName từ email (phần trước @)
    var userName = email?.Split('@')[0] ?? "";
    
    _logger.LogInformation("Google user info - Email: {Email}, FullName: {FullName}, GivenName: {GivenName}, Surname: {Surname}", 
        email, fullName, googleName, googleSurname);

    if (string.IsNullOrEmpty(email))
    {
        return RedirectToPage("/Account/Login", new { ErrorMessage = "Không lấy được email từ Google" });
    }

    // Gọi Service với đầy đủ thông tin
    var request = new ExternalLoginRequest 
    { 
        Email = email, 
        FullName = fullName ?? $"{googleName} {googleSurname}".Trim() ?? userName,
        UserName = userName,  // Thêm UserName
        Role = selectedRole
    };
    
    var authResult = await _accountService.LoginExternalAsync(request);

    if (authResult.Success && authResult.User != null)
    {
        // Lưu token vào cookie
        if (!string.IsNullOrEmpty(authResult.AccessToken))
        {
            Response.Cookies.Append("AccessToken", authResult.AccessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7),
                Path = "/"
            });
        }

        if (!string.IsNullOrEmpty(authResult.RefreshToken))
        {
            Response.Cookies.Append("RefreshToken", authResult.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7),
                Path = "/"
            });
        }

        // Tạo claims - QUAN TRỌNG: Thêm UserName claim
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, authResult.User.Id),
            new Claim(ClaimTypes.Name, authResult.User.UserName ?? authResult.User.Email ?? email), // UserName để hiển thị
            new Claim(ClaimTypes.Email, authResult.User.Email ?? email),
            new Claim("FullName", authResult.User.FullName ?? fullName ?? ""),
            new Claim("UserName", authResult.User.UserName ?? userName), // Thêm claim UserName riêng
            new Claim("AccessToken", authResult.AccessToken ?? "")
        };

        if (authResult.Roles != null)
        {
            foreach (var roleClaim in authResult.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, roleClaim));
            }
        }

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

        // Lưu thêm vào session để dễ truy xuất
        var userJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            authResult.User.Id,
            authResult.User.Email,
            UserName = authResult.User.UserName ?? userName,
            FullName = authResult.User.FullName ?? fullName,
            authResult.User.PrimaryRole
        });
        HttpContext.Session.SetString("CurrentUser", userJson);
var sessionUser = new
{
    authResult.User.Id,
    authResult.User.Email,
    UserName = authResult.User.UserName ?? userName,
    FullName = authResult.User.FullName ?? fullName,
    PrimaryRole = authResult.User.PrimaryRole ?? selectedRole
};
HttpContext.Session.SetString("CurrentUser", JsonSerializer.Serialize(sessionUser));
        _logger.LogInformation("External login successful for user: {Email}, UserName: {UserName}, Role: {Role}", 
            email, authResult.User.UserName ?? userName, selectedRole);
        
        return Redirect(returnUrl ?? "/");
    }

    return RedirectToPage("/Account/Login", new { ErrorMessage = authResult.Message ?? "Đăng nhập thất bại" });
}

        // Refresh Token
        [HttpPost("refresh-token")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshToken()
        {
            var refreshToken = Request.Cookies["refreshToken"]
                ?? throw new ErrorException("Refresh token không tồn tại", StatusCodes.Status401Unauthorized);

            var result = await _accountService.RefreshTokenAsync(refreshToken);
            if (!result.Success)
            {
                Response.Cookies.Delete("refreshToken");
                return Unauthorized(result.Message ?? "Refresh token không hợp lệ");
            }

            SetRefreshTokenCookie(result.RefreshToken);
            return Ok(new
            {
                result.AccessToken,
                result.RefreshToken,
                User = BuildUserResponse(result.User, result.Roles)
            });
        }

        // Logout
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            var userId = GetCurrentUserId();
            var refreshToken = Request.Cookies["refreshToken"];

            await _accountService.LogoutAsync(userId, refreshToken);
            Response.Cookies.Delete("refreshToken");
            Response.Cookies.Delete("AccessToken");

            return Ok(new { Message = "Đăng xuất thành công" });
        }

        // Forgot Password
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            if (string.IsNullOrEmpty(request?.Email)) return BadRequest("Email không hợp lệ");

            var result = await _accountService.ForgotPasswordAsync(request.Email);
            if (!result.Success) return BadRequest(result);

            return Ok(new { Message = "Nếu email tồn tại, bạn sẽ nhận được hướng dẫn đặt lại mật khẩu" });
        }

        // Reset Password
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _accountService.ResetPasswordAsync(request);
            if (!result.Success) return BadRequest(result);

            return Ok(new { Message = "Đặt lại mật khẩu thành công" });
        }

        // Change Password
        [HttpPost("change-password")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var result = await _accountService.ChangePasswordAsync(userId, request);
            if (!result.Success) return BadRequest(result);

            return Ok(new { Message = "Đổi mật khẩu thành công" });
        }

        // Get Current User
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = GetCurrentUserId();
            var user = await _userManager.FindByIdAsync(userId)
                ?? throw new ErrorException("Không tìm thấy người dùng", StatusCodes.Status404NotFound);

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(BuildUserResponse(user, roles));
        }

        // Update Profile
        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var result = await _accountService.UpdateProfileAsync(userId, request);
            if (!result.Success) return BadRequest(result);

            var user = await _userManager.FindByIdAsync(userId);
            var roles = await _userManager.GetRolesAsync(user);

            return Ok(new
            {
                Message = "Cập nhật thông tin thành công",
                User = BuildUserResponse(user, roles)
            });
        }

        // Admin: Get All Users
        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllUsers([FromQuery] UserQueryParams queryParams)
        {
            var result = await _accountService.GetAllUsersAsync(queryParams);

            var usersWithRoles = new List<object>();
            foreach (var user in result.Items)
            {
                var roles = await _userManager.GetRolesAsync(user);
                usersWithRoles.Add(new
                {
                    user.Id,
                    user.Email,
                    user.UserName,
                    user.FullName,
                    user.PhoneNumber,
                    user.EmailConfirmed,
                    Roles = roles,
                    PrimaryRole = DeterminePrimaryRole(roles),
                    user.CreatedAt,
                    user.UpdatedAt,
                    HasCandidateProfile = user.CandidateProfile != null,
                    HasEmployerProfile = user.Employer != null
                });
            }

            return Ok(new
            {
                Items = usersWithRoles,
                result.TotalCount,
                queryParams.Page,
                queryParams.PageSize
            });
        }

        // Admin: Get User By Id
        [HttpGet("users/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserById(string id)
        {
            var user = await _userManager.FindByIdAsync(id)
                ?? throw new ErrorException("Không tìm thấy người dùng", StatusCodes.Status404NotFound);

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(BuildUserResponse(user, roles, isAdminView: true));
        }

        // Admin: Update User Role
        [HttpPut("users/{userId}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateUserRole(string userId, [FromBody] UpdateRoleRequest request)
        {
            if (string.IsNullOrEmpty(request?.Role)) return BadRequest("Role không hợp lệ");

            var result = await _accountService.UpdateUserRoleAsync(userId, request.Role);
            if (!result.Success) return BadRequest(result);

            return Ok(new { Message = "Cập nhật role thành công" });
        }

        // Admin: Delete User
        [HttpDelete("users/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == userId) return BadRequest("Không thể xóa tài khoản của chính bạn");

            var result = await _accountService.DeleteUserAsync(userId);
            if (!result.Success) return BadRequest(result);

            return Ok(new { Message = "Xóa người dùng thành công" });
        }

        // Verify Email
        [HttpGet("verify-email")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyEmail([FromQuery] string userId, [FromQuery] string token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return BadRequest("Thiếu thông tin xác thực");

            var result = await _accountService.VerifyEmailAsync(userId, token);
            if (!result.Success) return BadRequest(result);

            var clientUrl = _configuration["ApiSettings:ClientUrl"] ?? "https://localhost:5001";
            return Redirect($"{clientUrl}/login?verified=true");
        }

        // Resend Verification Email
        [HttpPost("resend-verification-email")]
        [Authorize]
        public async Task<IActionResult> ResendVerificationEmail()
        {
            var userId = GetCurrentUserId();
            var result = await _accountService.ResendVerificationEmailAsync(userId);
            if (!result.Success) return BadRequest(result);

            return Ok(new { Message = "Đã gửi email xác thực thành công" });
        }
    }
}