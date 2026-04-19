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
    public class SavedJobsModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<SavedJobsModel> _logger;

        public SavedJobsModel(JobService jobService, ILogger<SavedJobsModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public PagedResult<JobListDto> SavedJobs { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true, Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [BindProperty(SupportsGet = true)]
        public int PageSize { get; set; } = 10;

       public async Task<IActionResult> OnGetAsync()
{
    CurrentPage = CurrentPage < 1 ? 1 : CurrentPage;
    if (PageSize < 1) PageSize = 10;
    if (PageSize > 100) PageSize = 100;

    try
    {
        var response = await _jobService.GetSavedJobsAsync(CurrentPage, PageSize);
        
        if (response.Success && response.Data != null)
        {
            SavedJobs = response.Data;
            if (SavedJobs.Page < 1) SavedJobs.Page = CurrentPage;
            if (SavedJobs.PageSize < 1) SavedJobs.PageSize = PageSize;
            _logger.LogInformation("Loaded {Count} saved jobs", SavedJobs.Items?.Count ?? 0);
        }
        else
        {
            ErrorMessage = response.Message ?? "Không thể tải danh sách việc làm đã lưu";
        }
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error loading saved jobs");
        ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
    }

    return Page();
}

        public async Task<IActionResult> OnPostUnsaveAsync(int jobId)
        {
            try
            {
                var response = await _jobService.UnsaveJobAsync(jobId);

                if (response.Success)
                {
                    SuccessMessage = "Đã bỏ lưu việc làm thành công";
                    _logger.LogInformation("Unsaved job {JobId} successfully", jobId);
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể bỏ lưu việc làm";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unsaving job {JobId}", jobId);
                ErrorMessage = "Có lỗi xảy ra khi bỏ lưu việc làm";
            }

            return RedirectToPage(new { page = CurrentPage, PageSize });
        }
    }
}
