using api.DTOs.Employer;
using api.DTOs.Job;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer
{
    public class DetailModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly EmployerService _employerService;
        private readonly ILogger<DetailModel> _logger;

        public DetailModel(JobService jobService, EmployerService employerService, ILogger<DetailModel> logger)
        {
            _jobService = jobService;
            _employerService = employerService;
            _logger = logger;
        }

        public EmployerDto? Employer { get; set; }
        public List<JobListDto> LatestJobs { get; set; } = new();
        public int TotalJobs { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                _logger.LogInformation("Loading employer detail for ID: {EmployerId}", id);

                // Lấy thông tin nhà tuyển dụng
                var employerResponse = await _employerService.GetEmployerByIdAsync(id);
                
                if (employerResponse.Success && employerResponse.Data != null)
                {
                    Employer = employerResponse.Data;
                    
                    // Lấy danh sách việc làm của nhà tuyển dụng này
                    var jobsResponse = await _jobService.GetPublicJobsAsync(
                        employerId: id, 
                        sort: "latest", 
                        page: 1,
                        pageSize: 5
                    );
                    
                    if (jobsResponse.Success && jobsResponse.Data != null)
                    {
                        LatestJobs = jobsResponse.Data.Items ?? new List<JobListDto>();
                        TotalJobs = jobsResponse.Data.TotalCount;
                    }
                    
                    _logger.LogInformation("Loaded employer: {CompanyName}, Total jobs: {TotalJobs}", 
                        Employer.CompanyName, TotalJobs);
                }
                else
                {
                    _logger.LogWarning("Employer {EmployerId} not found", id);
                    ErrorMessage = "Không tìm thấy thông tin nhà tuyển dụng";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employer detail for ID: {EmployerId}", id);
                ErrorMessage = "Có lỗi xảy ra khi tải thông tin nhà tuyển dụng";
            }

            return Page();
        }
    }
}