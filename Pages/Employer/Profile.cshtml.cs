using api.DTOs.Employer;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
               Roles = "Employer")]
    public class ProfileModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<ProfileModel> _logger;

        public ProfileModel(JobService jobService, IWebHostEnvironment webHostEnvironment, ILogger<ProfileModel> logger)
        {
            _jobService = jobService;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }

        public EmployerDto? Employer { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        [BindProperty]
        public UpdateEmployerDto Input { get; set; } = new();

        [BindProperty]
        public IFormFile? LogoFile { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var response = await _jobService.GetCurrentEmployerInfoAsync();
                
                if (response.Success && response.Data != null)
                {
                    Employer = response.Data;
                    
                    Input = new UpdateEmployerDto
                    {
                        CompanyName = Employer.CompanyName,
                        CompanyLogo = Employer.CompanyLogo,
                        CompanyAddress = Employer.CompanyAddress,
                        Website = Employer.Website,
                        Description = Employer.Description,
                        TaxCode = Employer.TaxCode
                    };
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải thông tin công ty";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employer profile");
                ErrorMessage = "Có lỗi xảy ra khi tải thông tin";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            try
            {
                // Xử lý upload logo nếu có
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "employer-logos");
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}_{LogoFile.FileName}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await LogoFile.CopyToAsync(fileStream);
                    }

                    Input.CompanyLogo = $"/uploads/employer-logos/{uniqueFileName}";
                }

                var response = await _jobService.UpdateEmployerProfileAsync(Input);
                
                if (response.Success && response.Data != null)
                {
                    SuccessMessage = "Cập nhật thông tin công ty thành công!";
                    Employer = response.Data; // Cập nhật lại dữ liệu hiển thị
                    
                    // Reset Input với dữ liệu mới
                    Input = new UpdateEmployerDto
                    {
                        CompanyName = Employer.CompanyName,
                        CompanyLogo = Employer.CompanyLogo,
                        CompanyAddress = Employer.CompanyAddress,
                        Website = Employer.Website,
                        Description = Employer.Description,
                        TaxCode = Employer.TaxCode
                    };
                }
                else
                {
                    ErrorMessage = response.Message ?? "Cập nhật thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating employer profile");
                ErrorMessage = "Có lỗi xảy ra khi cập nhật thông tin";
            }

            return Page();
        }
    }
}