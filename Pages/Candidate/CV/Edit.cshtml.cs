using api.DTOs.CV;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate.CV
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                       Roles = "Candidate")]
    public class EditModel : PageModel
    {
        private readonly CvService _cvService;
        private readonly ILogger<EditModel> _logger;

        public EditModel(CvService cvService, ILogger<EditModel> logger)
        {
            _cvService = cvService;
            _logger = logger;
        }

        public CvUploadedResponse? CV { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                _logger.LogInformation("Loading CV {CvId} for editing", id);

                // Gọi API lấy danh sách CV
                var response = await _cvService.GetAllCvsAsync();
                
                if (response.Success && response.Data != null)
                {
                    CV = response.Data.FirstOrDefault(c => c.CvId == id);
                    
                    if (CV != null)
                    {
                        _logger.LogInformation("Successfully loaded CV: {FileName}", CV.FileName);
                    }
                    else
                    {
                        ErrorMessage = "Không tìm thấy CV";
                        _logger.LogWarning("CV {CvId} not found", id);
                    }
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách CV";
                    _logger.LogWarning("Failed to load CVs: {Message}", response.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading CV {CvId} for editing", id);
                ErrorMessage = "Có lỗi xảy ra khi tải CV. Vui lòng thử lại sau.";
            }

            return Page();
        }
    }
}