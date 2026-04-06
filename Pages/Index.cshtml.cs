using api.DTOs.Job;
// using api.DTOs.Accounts;
using api.DTOs.Employer;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages
{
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

        public List<JobListDto> LatestJobs { get; set; } = new();
        public List<EmployerDto> TopEmployers { get; set; } = new();

        public int TotalJobs { get; set; }
        public int TotalEmployers { get; set; }
        public int TotalCandidates { get; set; }
        public int TotalApplications { get; set; }

        // Pages/Index.cshtml.cs
        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                // Lấy 6 công việc mới nhất
                var jobsResponse = await _jobService.GetPublicJobsAsync(
                    page: 1,
                    pageSize: 6,
                    sort: "latest"
                );

                if (jobsResponse.Success && jobsResponse.Data != null)
                {
                    LatestJobs = jobsResponse.Data.Items ?? new List<JobListDto>();
                    TotalJobs = jobsResponse.Data.TotalCount;
                    _logger.LogInformation("Loaded {Count} latest jobs", LatestJobs.Count);
                }

                // Lấy top nhà tuyển dụng
                var employersResponse = await _employerService.GetTopEmployersAsync(6);
                if (employersResponse.Success && employersResponse.Data != null)
                {
                    TopEmployers = employersResponse.Data;
                    TotalEmployers = TopEmployers.Count;

                    // LOG QUAN TRỌNG
                    _logger.LogInformation("========== EMPLOYER DEBUG ==========");
                    _logger.LogInformation("Employers response success: {Success}", employersResponse.Success);
                    _logger.LogInformation("Employers data count: {Count}", employersResponse.Data?.Count ?? 0);

                    if (TopEmployers.Any())
                    {
                        foreach (var emp in TopEmployers)
                        {
                            _logger.LogInformation("Employer: {Name}, TotalJobs: {TotalJobs}",
                                emp.CompanyName, emp.TotalJobs);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("TopEmployers list is empty!");
                    }
                    _logger.LogInformation("===================================");
                }
                else
                {
                    _logger.LogWarning("Employers response failed: {Message}", employersResponse?.Message);
                }

                // Lấy thống kê khác
                TotalCandidates = 2500;
                TotalApplications = 5000;

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading index page");
                return Page();
            }
        }
    }
}