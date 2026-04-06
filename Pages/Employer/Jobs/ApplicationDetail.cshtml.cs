// Pages/Employer/Jobs/ApplicationDetail.cshtml.cs
using api.DTOs.Job;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer.Jobs
{
    [Authorize(Roles = "Employer")]
    public class ApplicationDetailModel : PageModel
    {
        private readonly EmployerService _employerService;
        private readonly JobService _jobService;
        private readonly ILogger<ApplicationDetailModel> _logger;

        public ApplicationDetailModel(JobService jobService, EmployerService employerService, ILogger<ApplicationDetailModel> logger)
        {
            _jobService = jobService;
            _employerService = employerService;
            _logger = logger;
        }

        public JobApplicationDetailDto Application { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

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
            await LoadApplication(id);
            return Page();
        }

        private async Task LoadApplication(int id)
        {
            try
            {
                var response = await _employerService.GetApplicationDetailAsync(id);
                if (response.Success && response.Data != null)
                {
                    Application = response.Data;
                    ApplicationId = id;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không tìm thấy thông tin ứng viên";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải chi tiết đơn ứng tuyển {ApplicationId}", id);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }
        }

        public async Task<IActionResult> OnPostUpdateStatusAsync(int id)
        {
            try
            {
                var response = await _jobService.UpdateApplicationStatusAsync(id, NewStatus, Feedback);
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
                _logger.LogError(ex, "Lỗi khi cập nhật trạng thái đơn ứng tuyển {ApplicationId}", id);
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại";
            }

            await LoadApplication(id);
            return Page();
        }
    }
}