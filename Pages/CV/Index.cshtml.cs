using api.DTOs.CV;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate.CV
{
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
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
        public string SuccessMessage { get; set; } = string.Empty;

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
                    ErrorMessage = response.Message ?? "Tải lên thất bại";

                    // Log chi tiết lỗi để debug
                    if (response.Errors != null && response.Errors.Any())
                    {
                        foreach (var error in response.Errors)
                        {
                            _logger.LogError("Upload error detail: {Error}", error);
                        }
                    }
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
            // TODO: Implement gọi API xóa CV (ví dụ: DELETE /api/cv/{id})
            // Hiện tại giả lập thành công
            TempData["SuccessMessage"] = $"Đã xóa CV ID {id} thành công!";
            await LoadCVsAsync();
            return RedirectToPage();
        }

        private async Task LoadCVsAsync()
        {
            // TODO: Implement gọi API lấy danh sách CV
            // Ví dụ: var apiResponse = await _cvService.GetAllCvsAsync();
            // CVs = apiResponse.Success ? apiResponse.Data ?? new() : new();

            // Tạm thời để danh sách rỗng hoặc mock data
            CVs = new List<CvUploadedResponse>
            {
                // Mock nếu cần test UI
                // new CvUploadedResponse { CvId = 1, FileName = "CV_NguyenVanA.pdf", FileSize = 2500000, IsDefault = true, CreatedAt = DateTime.Now.AddDays(-5), FileUrl = "/cvs/sample.pdf" }
            };
        }
    }
}