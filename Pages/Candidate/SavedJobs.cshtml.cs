// Pages/Candidate/SavedJobs.cshtml.cs
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate
{
    [Authorize(Roles = "Candidate")]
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

        [BindProperty(SupportsGet = true)]
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        [BindProperty]
        public int JobToRemove { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            await LoadSavedJobs();
            return Page();
        }

        private async Task LoadSavedJobs()
        {
            try
            {
                var response = await _jobService.GetSavedJobsAsync(Page, PageSize);
                if (response.Success)
                {
                    SavedJobs = response.Data ?? new PagedResult<JobListDto>();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách việc làm đã lưu";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách job đã lưu");
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }
        }

        public async Task<IActionResult> OnPostRemoveAsync(int jobId)
        {
            try
            {
                var response = await _jobService.UnsaveJobAsync(jobId);
                if (response.Success)
                {
                    SuccessMessage = "Đã xóa khỏi danh sách đã lưu";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể xóa việc làm";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa job đã lưu {JobId}", jobId);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostApplyAsync(int jobId)
        {
            return RedirectToPage("/Jobs/Detail", new { id = jobId });
        }
    }
}