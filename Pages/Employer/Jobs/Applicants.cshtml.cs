// Pages/Employer/Jobs/Applicants.cshtml.cs
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer.Jobs
{
    [Authorize(Roles = "Employer")]
    public class ApplicantsModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<ApplicantsModel> _logger;

        public ApplicantsModel(JobService jobService, ILogger<ApplicantsModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public PagedResult<JobApplicationDto> Applicants { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Sort { get; set; } = "applied_date_desc";

        [BindProperty(SupportsGet = true)]
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        [BindProperty]
        public int ApplicationId { get; set; }

        [BindProperty]
        public string NewStatus { get; set; } = string.Empty;

        [BindProperty]
        public string? Feedback { get; set; }

        public Dictionary<string, string> StatusColors { get; set; } = new()
        {
            ["Pending"] = "warning",
            ["Reviewed"] = "info",
            ["Interviewed"] = "primary",
            ["Accepted"] = "success",
            ["Rejected"] = "danger"
        };

        public async Task<IActionResult> OnGetAsync(int id)
        {
            JobId = id;
            await LoadJobInfo(id);
            await LoadApplicants(id);
            return Page();
        }

        private async Task LoadJobInfo(int jobId)
        {
            try
            {
                var response = await _jobService.GetJobDetailAsync(jobId);
                if (response.Success && response.Data != null)
                {
                    JobTitle = response.Data.Title;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải thông tin job {JobId}", jobId);
            }
        }

        private async Task LoadApplicants(int jobId)
        {
            try
            {
                var response = await _jobService.GetJobApplicantsAsync(jobId, Status, Sort, Page, PageSize);
                if (response.Success)
                {
                    Applicants = response.Data ?? new PagedResult<JobApplicationDto>();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách ứng viên";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách ứng viên cho job {JobId}", jobId);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }
        }

        public async Task<IActionResult> OnPostUpdateStatusAsync(int id)
        {
            try
            {
                var response = await _jobService.UpdateApplicationStatusAsync(ApplicationId, NewStatus, Feedback);
                if (response.Success)
                {
                    SuccessMessage = "Cập nhật trạng thái thành công";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Cập nhật thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật trạng thái đơn ứng tuyển {ApplicationId}", ApplicationId);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            }

            return RedirectToPage(new { id });
        }

        public async Task<IActionResult> OnGetViewDetailAsync(int applicationId)
        {
            return RedirectToPage("./ApplicationDetail", new { id = applicationId });
        }
    }
}