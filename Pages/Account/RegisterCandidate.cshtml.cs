using api.DTOs.Accounts;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace api.Pages.Account
{
    public class RegisterCandidateModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<RegisterCandidateModel> _logger;

        public RegisterCandidateModel(AccountService accountService, ILogger<RegisterCandidateModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        public string ConfirmPassword { get; set; } = string.Empty;

        [BindProperty]
        public string FullName { get; set; } = string.Empty;

        [BindProperty]
        public string PhoneNumber { get; set; } = string.Empty;

        [BindProperty]
        public DateTime? DateOfBirth { get; set; }

        [BindProperty]
        public string? Gender { get; set; }

        [BindProperty]
        public string? Address { get; set; }

        [BindProperty]
        public string? CareerObjective { get; set; }

        [BindProperty]
        public int? ExperienceYears { get; set; }

        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Validation
            if (Password != ConfirmPassword)
            {
                ModelState.AddModelError(string.Empty, "Mật khẩu xác nhận không khớp");
                return Page();
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var request = new RegisterCandidateRequest
                {
                    Email = Email,
                    Password = Password,
                    FullName = FullName,
                    PhoneNumber = PhoneNumber,
                    DateOfBirth = DateOfBirth,
                    Gender = Gender,
                    Address = Address,
                    CareerObjective = CareerObjective,
                    ExperienceYears = ExperienceYears
                };

                _logger.LogInformation("Attempting to register candidate with email: {Email}", Email);

                var response = await _accountService.RegisterCandidateAsync(request);

                if (response?.Success == true && response.Data != null)
                {
                    _logger.LogInformation("Candidate registered successfully: {Email}", Email);
                    
                    // Lưu thông tin user vào session
                    if (response.Data.User != null)
                    {
                        string? userId = null;
                        
                        // Cast object sang UserResponse
                        if (response.Data.User is UserResponse userAsUserResponse)
                        {
                            var userJson = JsonSerializer.Serialize(userAsUserResponse);
                            HttpContext.Session.SetString("CurrentUser", userJson);
                            userId = userAsUserResponse.Id;
                            _logger.LogInformation("User saved to session: {UserId}", userId);
                        }
                        else
                        {
                            // Thử convert bằng JsonSerializer
                            try
                            {
                                var userJson = JsonSerializer.Serialize(response.Data.User);
                                var convertedUser = JsonSerializer.Deserialize<UserResponse>(userJson);
                                if (convertedUser != null)
                                {
                                    HttpContext.Session.SetString("CurrentUser", userJson);
                                    userId = convertedUser.Id;
                                    _logger.LogInformation("User saved to session (converted): {UserId}", userId);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error converting user data to UserResponse");
                            }
                        }
                    }
                    
                    // Lưu token vào cookie
                    if (!string.IsNullOrEmpty(response.Data.AccessToken))
                    {
                        Response.Cookies.Append("AccessToken", response.Data.AccessToken, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTime.UtcNow.AddDays(7)
                        });
                    }
                    
                    if (!string.IsNullOrEmpty(response.Data.RefreshToken))
                    {
                        Response.Cookies.Append("RefreshToken", response.Data.RefreshToken, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTime.UtcNow.AddDays(7)
                        });
                    }
                    
                    TempData["SuccessMessage"] = "Đăng ký tài khoản ứng viên thành công!";
                    return RedirectToPage("/Index");
                }
                else
                {
                    ErrorMessage = response?.Message ?? "Đăng ký thất bại";
                    _logger.LogWarning("Registration failed: {Message}", ErrorMessage);
                    
                    if (response?.Errors != null)
                    {
                        foreach (var error in response.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error);
                        }
                    }
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering candidate with email: {Email}", Email);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
                return Page();
            }
        }
    }
}