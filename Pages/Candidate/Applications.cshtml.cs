// Pages/Candidate/Applications.cshtml.cs
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate
{
    [Authorize(Roles = "Candidate")]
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
        public string ErrorMessage { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public Dictionary<string, string> StatusColors { get; set; } = new()
        {
            ["Pending"] = "warning",
            ["Reviewed"] = "info",
            ["Interviewed"] = "primary",
            ["Accepted"] = "success",
            ["Rejected"] = "danger"
        };

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var response = await _jobService.GetMyApplicationsAsync(Status, Page, PageSize);
                if (response.Success)
                {
                    Applications = response.Data ?? new PagedResult<JobApplicationDto>();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách ứng tuyển";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách ứng tuyển");
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }

            return Page();
        }
    }
}