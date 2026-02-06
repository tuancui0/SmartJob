using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using api.Models;
using api.Interfaces;
using api.Helpers;  // Cho ApiResponse
using api.DTOs.Paging;  // Cho ResultDTO
using api.DTOs.Accounts;  // Cho các DTO Account

namespace api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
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

        #region Đăng ký

        /// <summary>
        /// Đăng ký tài khoản ứng viên
        /// </summary>
        [HttpPost("register/candidate")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterCandidate([FromBody] RegisterCandidateRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var result = await _accountService.RegisterCandidateAsync(request);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Đăng ký thất bại",
                        Errors = result.Errors
                    });
                }

                // Set refresh token cookie
                SetRefreshTokenCookie(result.RefreshToken);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đăng ký ứng viên thành công",
                    Data = new
                    {
                        AccessToken = result.AccessToken,
                        RefreshToken = result.RefreshToken,
                        User = BuildUserResponse(result.User, result.Roles)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng ký ứng viên: {Email}", request.Email);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng ký. Vui lòng thử lại sau."
                });
            }
        }

        /// <summary>
        /// Đăng ký tài khoản nhà tuyển dụng
        /// </summary>
        [HttpPost("register/employer")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterEmployer([FromBody] RegisterEmployerRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var result = await _accountService.RegisterEmployerAsync(request);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Đăng ký thất bại",
                        Errors = result.Errors
                    });
                }

                // Set refresh token cookie
                SetRefreshTokenCookie(result.RefreshToken);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đăng ký nhà tuyển dụng thành công",
                    Data = new
                    {
                        AccessToken = result.AccessToken,
                        RefreshToken = result.RefreshToken,
                        User = BuildUserResponse(result.User, result.Roles)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng ký nhà tuyển dụng: {Email}", request.Email);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng ký. Vui lòng thử lại sau."
                });
            }
        }

        #endregion

        #region Đăng nhập

        /// <summary>
        /// Đăng nhập vào hệ thống
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var result = await _accountService.LoginAsync(request);

                if (!result.Success)
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = result.Message ?? "Thông tin đăng nhập không đúng"
                    });
                }

                // Set refresh token cookie
                SetRefreshTokenCookie(result.RefreshToken);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đăng nhập thành công",
                    Data = new
                    {
                        AccessToken = result.AccessToken,
                        RefreshToken = result.RefreshToken,
                        User = BuildUserResponse(result.User, result.Roles)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng nhập: {Email}", request.Email);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng nhập. Vui lòng thử lại sau."
                });
            }
        }

        #endregion

        #region Refresh Token

        /// <summary>
        /// Làm mới access token bằng refresh token
        /// </summary>
        [HttpPost("refresh-token")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshToken()
        {
            try
            {
                var refreshToken = Request.Cookies["refreshToken"];

                if (string.IsNullOrEmpty(refreshToken))
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Refresh token không tồn tại"
                    });
                }

                var result = await _accountService.RefreshTokenAsync(refreshToken);

                if (!result.Success)
                {
                    // Clear invalid refresh token
                    Response.Cookies.Delete("refreshToken");

                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = result.Message ?? "Refresh token không hợp lệ"
                    });
                }

                // Set new refresh token cookie
                SetRefreshTokenCookie(result.RefreshToken);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Làm mới token thành công",
                    Data = new
                    {
                        AccessToken = result.AccessToken,
                        RefreshToken = result.RefreshToken,
                        User = BuildUserResponse(result.User, result.Roles)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi refresh token");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi làm mới token"
                });
            }
        }

        #endregion

        #region Đăng xuất

        /// <summary>
        /// Đăng xuất khỏi hệ thống
        /// </summary>
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirst("uid")?.Value;
                var refreshToken = Request.Cookies["refreshToken"];

                if (!string.IsNullOrEmpty(userId))
                {
                    await _accountService.LogoutAsync(userId, refreshToken);
                }

                // Clear cookies
                Response.Cookies.Delete("refreshToken");

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đăng xuất thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng xuất");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi đăng xuất"
                });
            }
        }

        #endregion

        #region Quản lý mật khẩu

        /// <summary>
        /// Quên mật khẩu - Gửi email reset password
        /// </summary>
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Email không hợp lệ"
                    });
                }

                var result = await _accountService.ForgotPasswordAsync(request.Email);

                // Luôn trả về thành công (security best practice)
                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Nếu email tồn tại trong hệ thống, bạn sẽ nhận được hướng dẫn đặt lại mật khẩu"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email quên mật khẩu: {Email}", request.Email);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra. Vui lòng thử lại sau."
                });
            }
        }

        /// <summary>
        /// Đặt lại mật khẩu bằng token
        /// </summary>
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var result = await _accountService.ResetPasswordAsync(request);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Đặt lại mật khẩu thất bại"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đặt lại mật khẩu thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi reset password");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi đặt lại mật khẩu"
                });
            }
        }

        /// <summary>
        /// Thay đổi mật khẩu (đã đăng nhập)
        /// </summary>
        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var userId = User.FindFirst("uid")?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Không xác thực được người dùng"
                    });
                }

                var result = await _accountService.ChangePasswordAsync(userId, request);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Đổi mật khẩu thất bại"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đổi mật khẩu thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi mật khẩu");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi đổi mật khẩu"
                });
            }
        }

        #endregion

        #region Thông tin người dùng

        /// <summary>
        /// Lấy thông tin người dùng hiện tại
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = User.FindFirst("uid")?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Không xác thực được người dùng"
                    });
                }

                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return NotFound(new ApiResponse<object>
                    {
                        StatusCode = 404,
                        Success = false,
                        Message = "Không tìm thấy người dùng"
                    });
                }

                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Data = BuildUserResponse(user, roles)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin user hiện tại");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy thông tin người dùng"
                });
            }
        }

        /// <summary>
        /// Cập nhật thông tin cá nhân
        /// </summary>
        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var userId = User.FindFirst("uid")?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Không xác thực được người dùng"
                    });
                }

                var result = await _accountService.UpdateProfileAsync(userId, request);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Cập nhật thông tin thất bại"
                    });
                }

                // Lấy lại user với thông tin mới
                var user = await _userManager.FindByIdAsync(userId);
                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Cập nhật thông tin thành công",
                    Data = BuildUserResponse(user, roles)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật profile user");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật thông tin"
                });
            }
        }

        #endregion

        #region Quản lý User (Admin)

        /// <summary>
        /// Lấy danh sách người dùng (Chỉ Admin)
        /// </summary>
        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllUsers([FromQuery] UserQueryParams queryParams)
        {
            try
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
                        CreatedAt = user.CreatedAt,
                        UpdatedAt = user.UpdatedAt,
                        HasCandidateProfile = user.CandidateProfile != null,
                        HasEmployerProfile = user.Employer != null
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Data = new PagedResult<object>
                    {
                        Items = usersWithRoles,
                        TotalCount = result.TotalCount,
                        Page = queryParams.Page,
                        PageSize = queryParams.PageSize,
                        // TotalPages = (int)Math.Ceiling((double)result.TotalCount / queryParams.PageSize)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách users");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy danh sách người dùng"
                });
            }
        }

        /// <summary>
        /// Lấy thông tin chi tiết user (Chỉ Admin)
        /// </summary>
        [HttpGet("users/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserById(string id)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(id);

                if (user == null)
                {
                    return NotFound(new ApiResponse<object>
                    {
                        StatusCode = 404,
                        Success = false,
                        Message = "Không tìm thấy người dùng"
                    });
                }

                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Data = BuildUserResponse(user, roles, true) // true = admin view
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin user: {UserId}", id);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy thông tin người dùng"
                });
            }
        }

        /// <summary>
        /// Cập nhật role của user (Chỉ Admin)
        /// </summary>
        [HttpPut("users/{userId}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateUserRole(string userId, [FromBody] UpdateRoleRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Role không hợp lệ"
                    });
                }

                var result = await _accountService.UpdateUserRoleAsync(userId, request.Role);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Cập nhật role thất bại"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Cập nhật role thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật role cho user: {UserId}", userId);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật role"
                });
            }
        }

        /// <summary>
        /// Xóa user (Chỉ Admin)
        /// </summary>
        [HttpDelete("users/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            try
            {
                // Không cho phép xóa chính mình
                var currentUserId = User.FindFirst("uid")?.Value;
                if (currentUserId == userId)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Không thể xóa tài khoản của chính bạn"
                    });
                }

                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return NotFound(new ApiResponse<object>
                    {
                        StatusCode = 404,
                        Success = false,
                        Message = "Không tìm thấy người dùng"
                    });
                }

                var result = await _accountService.DeleteUserAsync(userId);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Xóa người dùng thất bại"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Xóa người dùng thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa user: {UserId}", userId);
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi xóa người dùng"
                });
            }
        }

        #endregion

        #region Xác thực Email

        /// <summary>
        /// Xác thực email bằng token
        /// </summary>
        [HttpPost("verify-email")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Token))
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = "Token không hợp lệ"
                    });
                }

                var result = await _accountService.VerifyEmailAsync(request.Token);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Xác thực email thất bại"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Xác thực email thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi verify email");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi xác thực email"
                });
            }
        }

        /// <summary>
        /// Gửi lại email xác thực
        /// </summary>
        [HttpPost("resend-verification-email")]
        [Authorize]
        public async Task<IActionResult> ResendVerificationEmail()
        {
            try
            {
                var userId = User.FindFirst("uid")?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Không xác thực được người dùng"
                    });
                }

                var result = await _accountService.ResendVerificationEmailAsync(userId);

                if (!result.Success)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        StatusCode = 400,
                        Success = false,
                        Message = result.Message ?? "Gửi email xác thực thất bại"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Đã gửi email xác thực thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi resend verification email");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi gửi email xác thực"
                });
            }
        }

        #endregion

        #region Helper Methods

        private void SetRefreshTokenCookie(string refreshToken)
        {
            var isProduction = _configuration.GetValue<bool>("IsProduction", false);

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = isProduction, // Chỉ gửi qua HTTPS (production)
                SameSite = isProduction ? SameSiteMode.Strict : SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7),
                Path = "/"
            };

            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }

        private object BuildUserResponse(User user, IList<string> roles, bool isAdminView = false)
        {
            var baseResponse = new
            {
                user.Id,
                user.Email,
                user.UserName,
                user.FullName,
                user.PhoneNumber,
                user.EmailConfirmed,
                Roles = roles,
                PrimaryRole = DeterminePrimaryRole(roles),
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };

            if (isAdminView)
            {
                return new
                {
                    baseResponse.Id,
                    baseResponse.Email,
                    baseResponse.UserName,
                    baseResponse.FullName,
                    baseResponse.PhoneNumber,
                    baseResponse.EmailConfirmed,
                    baseResponse.Roles,
                    baseResponse.PrimaryRole,
                    baseResponse.CreatedAt,
                    baseResponse.UpdatedAt,
                    HasCandidateProfile = user.CandidateProfile != null,
                    HasEmployerProfile = user.Employer != null,
                    LastLogin = user.RefreshTokenExpiryTime?.AddDays(-7) // Ước tính last login
                };
            }

            // Xác định và thêm profile theo role
            var primaryRole = DeterminePrimaryRole(roles);

            switch (primaryRole)
            {
                case "Candidate":
                    if (user.CandidateProfile != null)
                    {
                        return new
                        {
                            baseResponse.Id,
                            baseResponse.Email,
                            baseResponse.UserName,
                            baseResponse.FullName,
                            baseResponse.PhoneNumber,
                            baseResponse.EmailConfirmed,
                            baseResponse.Roles,
                            baseResponse.PrimaryRole,
                            baseResponse.CreatedAt,
                            baseResponse.UpdatedAt,
                            Profile = _mapper.Map<CandidateProfileDto>(user.CandidateProfile)
                        };
                    }
                    break;

                case "Employer":
                    if (user.Employer != null)
                    {
                        return new
                        {
                            baseResponse.Id,
                            baseResponse.Email,
                            baseResponse.UserName,
                            baseResponse.FullName,
                            baseResponse.PhoneNumber,
                            baseResponse.EmailConfirmed,
                            baseResponse.Roles,
                            baseResponse.PrimaryRole,
                            baseResponse.CreatedAt,
                            baseResponse.UpdatedAt,
                            Profile = _mapper.Map<EmployerDto>(user.Employer)
                        };
                    }
                    break;

                case "Admin":
                    // Admin có thể có cả candidate và employer profile
                    object profile = null;

                    if (user.CandidateProfile != null)
                    {
                        profile = _mapper.Map<CandidateProfileDto>(user.CandidateProfile);
                    }
                    else if (user.Employer != null)
                    {
                        profile = _mapper.Map<EmployerDto>(user.Employer);
                    }

                    return new
                    {
                        baseResponse.Id,
                        baseResponse.Email,
                        baseResponse.UserName,
                        baseResponse.FullName,
                        baseResponse.PhoneNumber,
                        baseResponse.EmailConfirmed,
                        baseResponse.Roles,
                        baseResponse.PrimaryRole,
                        baseResponse.CreatedAt,
                        baseResponse.UpdatedAt,
                        Profile = profile
                    };
            }

            return baseResponse;
        }

        private string DeterminePrimaryRole(IList<string> roles)
        {
            if (roles.Contains("Admin")) return "Admin";
            if (roles.Contains("Employer")) return "Employer";
            if (roles.Contains("Candidate")) return "Candidate";
            return "User";
        }

        #endregion
    }
}