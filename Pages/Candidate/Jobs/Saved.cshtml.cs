using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate.Jobs
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                       Roles = "Candidate")]
    public class SavedModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<SavedModel> _logger;

        public SavedModel(JobService jobService, ILogger<SavedModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public PagedResult<JobListDto>? Jobs { get; set; }

        public async Task<IActionResult> OnGetAsync(int page = 1, int pageSize = 10)
        {
            try
            {
                _logger.LogInformation("Loading saved jobs for candidate, page: {Page}", page);

                var response = await _jobService.GetSavedJobsAsync(page, pageSize);

                if (response.Success && response.Data != null)
                {
                    Jobs = response.Data;
                    _logger.LogInformation("Loaded {Count} saved jobs out of {Total}", 
                        Jobs.Items?.Count ?? 0, Jobs.TotalCount);
                }
                else
                {
                    _logger.LogWarning("Failed to load saved jobs: {Message}", response.Message);
                    TempData["ErrorMessage"] = response.Message ?? "Không thể tải danh sách việc làm đã lưu";
                    Jobs = new PagedResult<JobListDto>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading saved jobs");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tải danh sách việc làm đã lưu";
                Jobs = new PagedResult<JobListDto>();
            }

            return Page();
        }
    }
}