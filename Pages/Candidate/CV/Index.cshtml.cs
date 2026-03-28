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
    public class IndexModel : PageModel
    {
        private readonly CvService _cvService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(CvService cvService, ILogger<IndexModel> logger)
        {
            _cvService = cvService;
            _logger = logger;
        }

        [BindProperty]
        public IFormFile? CvFile { get; set; }

        [BindProperty]
        public bool IsDefault { get; set; }

        public List<CvUploadedResponse> CVs { get; set; } = new();

        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync()
        {
            await LoadCVsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (CvFile == null || CvFile.Length == 0)
            {
                ErrorMessage = "Vui lòng chọn file CV";
                await LoadCVsAsync();
                return Page();
            }

            try
            {
                var response = await _cvService.UploadCvAsync(CvFile, IsDefault);

                if (response.Success && response.Data != null)
                {
                    TempData["SuccessMessage"] = "Tải lên CV thành công!";
                    await LoadCVsAsync();
                    return RedirectToPage();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Tải lên thất bại. Vui lòng thử lại.";
                    _logger.LogWarning("Upload failed: {Message}", ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading CV from frontend");
                ErrorMessage = "Có lỗi xảy ra: " + ex.Message;
            }

            await LoadCVsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            try
            {
                var response = await _cvService.DeleteCvAsync(id);
                if (response.Success)
                {
                    TempData["SuccessMessage"] = "Xóa CV thành công!";
                }
                else
                {
                    TempData["ErrorMessage"] = response.Message ?? "Xóa CV thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting CV {CvId}", id);
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi xóa CV";
            }

            await LoadCVsAsync();
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostSetDefaultAsync(int id)
        {
            try
            {
                // Gọi service để gửi request đến API backend
                var response = await _cvService.SetDefaultCvAsync(id);

                if (response.Success)
                {
                    TempData["SuccessMessage"] = "Đặt CV mặc định thành công!";
                }
                else
                {
                    TempData["ErrorMessage"] = response.Message ?? "Đặt CV mặc định thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting default CV {CvId}", id);
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi đặt CV mặc định";
            }

            // Reload lại danh sách CV để hiển thị thay đổi
            await LoadCVsAsync();
            return RedirectToPage();
        }

        private async Task LoadCVsAsync()
        {
            try
            {
                _logger.LogInformation("Loading CVs for current user");

                var response = await _cvService.GetAllCvsAsync();

                if (response.Success && response.Data != null)
                {
                    CVs = response.Data;
                    _logger.LogInformation("Loaded {Count} CVs", CVs.Count);
                }
                else
                {
                    _logger.LogWarning("Failed to load CVs: {Message}", response.Message);
                    CVs = new List<CvUploadedResponse>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading CVs");
                CVs = new List<CvUploadedResponse>();
            }
        }
    }
}