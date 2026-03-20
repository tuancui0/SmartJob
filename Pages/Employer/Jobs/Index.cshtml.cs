// Pages/Employer/Jobs/Index.cshtml.cs
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer.Jobs
{
    [Authorize(Roles = "Employer")]
    public class IndexModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(JobService jobService, ILogger<IndexModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public PagedResult<JobEmployerDto> Jobs { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        [BindProperty]
        public int JobIdToChangeStatus { get; set; }

        [BindProperty]
        public string NewStatus { get; set; } = string.Empty;

        public Dictionary<string, string> StatusBadges { get; set; } = new()
        {
            ["Active"] = "success",
            ["Inactive"] = "secondary",
            ["Expired"] = "danger",
            ["Draft"] = "warning"
        };

        public async Task<IActionResult> OnGetAsync()
        {
            await LoadJobs();
            return Page();
        }

        private async Task LoadJobs()
        {
            try
            {
                var response = await _jobService.GetEmployerJobsAsync(Status, Page, PageSize);
                if (response.Success)
                {
                    Jobs = response.Data ?? new PagedResult<JobEmployerDto>();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách tin tuyển dụng";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách job của employer");
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }
        }

        public async Task<IActionResult> OnPostChangeStatusAsync()
        {
            try
            {
                var response = await _jobService.ChangeJobStatusAsync(JobIdToChangeStatus, NewStatus);
                if (response.Success)
                {
                    SuccessMessage = $"Đã cập nhật trạng thái tin tuyển dụng thành công";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể cập nhật trạng thái";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đổi trạng thái job {JobId}", JobIdToChangeStatus);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            try
            {
                var response = await _jobService.DeleteJobAsync(id);
                if (response.Success)
                {
                    SuccessMessage = "Đã xóa tin tuyển dụng thành công";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể xóa tin tuyển dụng";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa job {JobId}", id);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            }

            return RedirectToPage();
        }
    }
}