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
        private readonly IWebHostEnvironment _webHostEnvironment;

        public RegisterEmployerModel(
            AccountService accountService, 
            ILogger<RegisterEmployerModel> logger,
            IWebHostEnvironment webHostEnvironment)
        {
            _accountService = accountService;
            _logger = logger;
            _webHostEnvironment = webHostEnvironment;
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

        [BindProperty]
        public IFormFile? CompanyLogoFile { get; set; }

        [BindProperty]
        public string? CompanyLogoBase64 { get; set; }

        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        public void OnGet()
        {
        }

        private async Task<string?> SaveCompanyLogoAsync()
        {
            // Ưu tiên file upload
            if (CompanyLogoFile != null && CompanyLogoFile.Length > 0)
            {
                // Kiểm tra kích thước (tối đa 2MB)
                if (CompanyLogoFile.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError(string.Empty, "File logo quá lớn (tối đa 2MB)");
                    return null;
                }

                // Kiểm tra định dạng
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var extension = Path.GetExtension(CompanyLogoFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(string.Empty, "Chỉ hỗ trợ file JPG, JPEG, PNG, GIF, WEBP");
                    return null;
                }

                // Tạo tên file duy nhất
                var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                var uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "employer-logos");
                
                // Tạo thư mục nếu chưa tồn tại
                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                var filePath = Path.Combine(uploadFolder, uniqueFileName);
                
                // Lưu file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await CompanyLogoFile.CopyToAsync(stream);
                }

                // Trả về URL tương đối
                return $"/uploads/employer-logos/{uniqueFileName}";
            }
            
            // Nếu có base64 (từ preview)
            if (!string.IsNullOrEmpty(CompanyLogoBase64) && CompanyLogoBase64.StartsWith("data:image"))
            {
                try
                {
                    var base64Data = CompanyLogoBase64.Substring(CompanyLogoBase64.IndexOf(',') + 1);
                    var imageData = Convert.FromBase64String(base64Data);
                    
                    var extension = CompanyLogoBase64.Contains("png") ? ".png" : ".jpg";
                    var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                    var uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "employer-logos");
                    
                    if (!Directory.Exists(uploadFolder))
                    {
                        Directory.CreateDirectory(uploadFolder);
                    }

                    var filePath = Path.Combine(uploadFolder, uniqueFileName);
                    await System.IO.File.WriteAllBytesAsync(filePath, imageData);
                    
                    return $"/uploads/employer-logos/{uniqueFileName}";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error saving logo from base64");
                }
            }

            return null;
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
                // Lưu logo và lấy URL
                var logoUrl = await SaveCompanyLogoAsync();
                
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
                    TaxCode = TaxCode,
                    CompanyLogo = logoUrl  // THÊM DÒNG NÀY - GỬI LOGO LÊN BACKEND
                };

                _logger.LogInformation("Attempting to register employer with email: {Email}, company: {Company}, logo: {Logo}", 
                    Email, CompanyName, logoUrl);

                var response = await _accountService.RegisterEmployerAsync(request);

                if (response?.Success == true && response.Data != null)
                {
                    _logger.LogInformation("Employer registered successfully: {Email}", Email);
                    
                    // Lưu thông tin user vào session
                    if (response.Data.User != null)
                    {
                        try
                        {
                            var userJson = JsonSerializer.Serialize(response.Data.User);
                            var convertedUser = JsonSerializer.Deserialize<UserResponse>(userJson);
                            if (convertedUser != null)
                            {
                                HttpContext.Session.SetString("CurrentUser", userJson);
                                _logger.LogInformation("User saved to session");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error converting user data");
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