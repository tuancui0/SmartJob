using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer.Jobs
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
               Roles = "Employer")]
    public class IndexModel : PageModel
    {
        private readonly EmployerService _employerService;

        private readonly JobService _jobService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(JobService jobService, EmployerService employerService, ILogger<IndexModel> logger)
        {
            _jobService = jobService;
            _employerService = employerService;
            _logger = logger;
        }

        public PagedResult<JobEmployerDto>? Jobs { get; set; }
        public string? CurrentStatus { get; set; }
        public int TotalAll { get; set; }
        public int TotalActive { get; set; }
        public int TotalInactive { get; set; }

        // THÊM CÁC PROPERTY NÀY CHO LOGO
        public string? CompanyLogo { get; set; }
        public string? CompanyName { get; set; }

        public async Task<IActionResult> OnGetAsync(string? status = null, int page = 1, int pageSize = 10)
        {
            // Validate and normalize page parameters
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            try
            {
                _logger.LogInformation("Loading employer jobs with status: {Status}, page: {Page}", status, page);

                CurrentStatus = status;

                // Lấy thông tin công ty hiện tại
                // Lấy thông tin công ty hiện tại
                var employerInfo = await _employerService.GetCurrentEmployerInfoAsync();
                if (employerInfo.Success && employerInfo.Data != null)
                {
                    CompanyLogo = employerInfo.Data.CompanyLogo;
                    CompanyName = employerInfo.Data.CompanyName;
                }
                else
                {
                    // Log lỗi nhưng không hiển thị
                    _logger.LogWarning("Failed to get employer info: {Message}", employerInfo.Message);
                    CompanyLogo = null;
                    CompanyName = "Công ty của bạn";
                }

                // Lấy tất cả để tính số lượng thống kê
                var allResponse = await _jobService.GetEmployerJobsAsync(null, 1, 1000);
                if (allResponse.Success && allResponse.Data != null)
                {
                    TotalAll = allResponse.Data.TotalCount;
                    TotalActive = allResponse.Data.Items?.Count(j => j.Status == "Active") ?? 0;
                    TotalInactive = TotalAll - TotalActive;
                }

                // Lấy dữ liệu theo filter
                var response = await _jobService.GetEmployerJobsAsync(status, page, pageSize);

                if (response.Success && response.Data != null)
                {
                    Jobs = response.Data;

                    // Fallback if API returned invalid page data
                    if (Jobs.Page < 1) Jobs.Page = page;
                    if (Jobs.PageSize < 1) Jobs.PageSize = pageSize;

                    _logger.LogInformation("Loaded {Count} jobs out of {Total}",
                        Jobs.Items?.Count ?? 0, Jobs.TotalCount);
                }
                else
                {
                    _logger.LogWarning("Failed to load jobs: {Message}", response.Message);
                    TempData["ErrorMessage"] = response.Message ?? "Không thể tải danh sách công việc";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employer jobs");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tải danh sách công việc";
            }

            return Page();
        }
    }
}