using api.DTOs.CV;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

// SỬA NAMESPACE CHO ĐÚNG VỚI ĐƯỜNG DẪN THỰC TẾ
namespace api.Pages.Candidate.CV
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                       Roles = "Candidate")]
    public class CreateFromTemplateModel : PageModel
    {
        private readonly CvService _cvService;
        private readonly ILogger<CreateFromTemplateModel> _logger;

        public CreateFromTemplateModel(CvService cvService, ILogger<CreateFromTemplateModel> logger)
        {
            _cvService = cvService;
            _logger = logger;
        }

        [BindProperty]
        public string TemplateName { get; set; } = string.Empty;

        [BindProperty]
        public CvData Data { get; set; } = new();

        [BindProperty]
        public string FileName { get; set; } = string.Empty;

        [BindProperty]
        public bool IsDefault { get; set; } = false;

        public List<CvTemplate> Templates { get; set; } = new();
        public CvTemplate? Template { get; set; }

        public async Task<IActionResult> OnGetAsync(string? templateName)
        {
            try
            {
                _logger.LogInformation("Loading templates");
                
                // Lấy danh sách tất cả template
                var templatesResponse = await _cvService.GetAllTemplatesAsync();
                if (templatesResponse.Success && templatesResponse.Data != null)
                {
                    Templates = templatesResponse.Data;
                    _logger.LogInformation("Loaded {Count} templates", Templates.Count);
                }

                if (!string.IsNullOrEmpty(templateName))
                {
                    TemplateName = templateName;
                    Template = Templates.FirstOrDefault(t => t.Name == templateName);
                    _logger.LogInformation("Selected template: {TemplateName}", templateName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading templates");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tải danh sách mẫu CV";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrEmpty(TemplateName))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn template";
                return RedirectToPage(new { templateName = TemplateName });
            }

            if (string.IsNullOrEmpty(FileName))
            {
                FileName = $"CV_{Data.FullName.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd}.html";
            }

            if (!FileName.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            {
                FileName += ".html";
            }

            try
            {
                _logger.LogInformation("Creating CV from template: {TemplateName}", TemplateName);
                
                var request = new CreateCvFromTemplateRequest
                {
                    TemplateName = TemplateName,
                    FileName = FileName,
                    IsDefault = IsDefault,
                    Data = Data
                };

                var response = await _cvService.CreateCvFromTemplateAsync(request);

                if (response.Success && response.Data != null)
                {
                    _logger.LogInformation("CV created successfully: {FileName}", FileName);
                    TempData["SuccessMessage"] = "Tạo CV thành công!";
                    return RedirectToPage("./Index");
                }
                else
                {
                    _logger.LogWarning("Failed to create CV: {Message}", response.Message);
                    TempData["ErrorMessage"] = response.Message ?? "Tạo CV thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating CV from template");
                TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại";
            }

            // Reload templates
            var templatesResponse = await _cvService.GetAllTemplatesAsync();
            if (templatesResponse.Success && templatesResponse.Data != null)
            {
                Templates = templatesResponse.Data;
                Template = Templates.FirstOrDefault(t => t.Name == TemplateName);
            }

            return Page();
        }
    }
}