using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                       Roles = "Candidate")]
    public class ApplicationsModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<ApplicationsModel> _logger;

        public ApplicationsModel(JobService jobService, ILogger<ApplicationsModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public PagedResult<JobApplicationDto> Applications { get; set; } = new();
        public string? Status { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(string? status = null, int page = 1, int pageSize = 10)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                _logger.LogInformation("Loading applications with status: {Status}, page: {Page}", status, page);

                Status = status;
                
                var response = await _jobService.GetMyApplicationsAsync(status, page, pageSize);

                if (response.Success && response.Data != null)
                {
                    Applications = response.Data;
                    if (Applications.Page < 1) Applications.Page = page;
                    if (Applications.PageSize < 1) Applications.PageSize = pageSize;
                    _logger.LogInformation("Loaded {Count} applications out of {Total}", 
                        Applications.Items?.Count ?? 0, Applications.TotalCount);
                }
                else
                {
                    _logger.LogWarning("Failed to load applications: {Message}", response.Message);
                    ErrorMessage = response.Message ?? "Không thể tải danh sách đã ứng tuyển";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading applications");
                ErrorMessage = "Có lỗi xảy ra khi tải danh sách đã ứng tuyển";
            }

            return Page();
        }
    }
}
