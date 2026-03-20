// Pages/Account/RegisterEmployer.cshtml.cs
using api.DTOs.Accounts;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace api.Pages.Account
{
    public class RegisterEmployerModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<RegisterEmployerModel> _logger;

        public RegisterEmployerModel(AccountService accountService, ILogger<RegisterEmployerModel> logger)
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
        public string CompanyName { get; set; } = string.Empty;

        [BindProperty]
        public string CompanyAddress { get; set; } = string.Empty;

        [BindProperty]
        public string? Website { get; set; }

        [BindProperty]
        public string? Description { get; set; }

        [BindProperty]
        public string? TaxCode { get; set; }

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
                var request = new RegisterEmployerRequest
                {
                    Email = Email,
                    Password = Password,
                    FullName = FullName,
                    PhoneNumber = PhoneNumber,
                    CompanyName = CompanyName,
                    CompanyAddress = CompanyAddress,
                    Website = Website,
                    Description = Description,
                    TaxCode = TaxCode
                };

                _logger.LogInformation("Attempting to register employer with email: {Email}, company: {Company}", 
                    Email, CompanyName);

                var response = await _accountService.RegisterEmployerAsync(request);

                if (response?.Success == true && response.Data != null)
                {
                    _logger.LogInformation("Employer registered successfully: {Email}", Email);
                    
                    // Log response data để debug
                    _logger.LogInformation("Access Token received: {TokenLength}", response.Data.AccessToken?.Length ?? 0);
                    _logger.LogInformation("Refresh Token received: {TokenLength}", response.Data.RefreshToken?.Length ?? 0);
                    
                    // Lưu thông tin user vào session - SỬA ĐOẠN NÀY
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
                                else
                                {
                                    _logger.LogWarning("Could not deserialize user data to UserResponse");
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error converting user data to UserResponse");
                            }
                        }
                        
                        // Kiểm tra lại session
                        var savedUser = HttpContext.Session.GetString("CurrentUser");
                        _logger.LogInformation("Session verification: {HasData}", !string.IsNullOrEmpty(savedUser));
                    }
                    else
                    {
                        _logger.LogWarning("User data is null in response");
                    }
                    
                    // Lưu token vào cookie nếu cần
                    if (!string.IsNullOrEmpty(response.Data.AccessToken))
                    {
                        Response.Cookies.Append("AccessToken", response.Data.AccessToken, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTime.UtcNow.AddDays(7)
                        });
                        _logger.LogInformation("AccessToken cookie saved");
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
                        _logger.LogInformation("RefreshToken cookie saved");
                    }
                    
                    TempData["SuccessMessage"] = "Đăng ký tài khoản nhà tuyển dụng thành công!";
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
                            _logger.LogWarning("Registration error: {Error}", error);
                        }
                    }
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering employer with email: {Email}", Email);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
                return Page();
            }
        }
    }
}