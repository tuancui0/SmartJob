using api.DTOs.Employer;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer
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

        public List<EmployerDto> Employers { get; set; } = new();
        public PagedResult<EmployerDto> EmployerPage { get; set; } = new();
        public string SearchKeyword { get; set; } = string.Empty;
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalEmployers { get; set; }
        public int TotalJobs { get; set; }
        public int TotalCandidates { get; set; } 
        public string ErrorMessage { get; set; } = string.Empty;
        private const int PageSize = 12;

        public async Task<IActionResult> OnGetAsync(string? search = null, int page = 1)
        {
            try
            {
                _logger.LogInformation("Loading employers list - search: {Search}, page: {Page}", search, page);

                SearchKeyword = search ?? string.Empty;
                CurrentPage = page < 1 ? 1 : page;

                var employersResponse = await _employerService.GetAllEmployersAsync(SearchKeyword, CurrentPage, PageSize);

                if (employersResponse.Success && employersResponse.Data != null)
                {
                    EmployerPage = employersResponse.Data;
                    if (EmployerPage.Page < 1) EmployerPage.Page = CurrentPage;
                    if (EmployerPage.PageSize < 1) EmployerPage.PageSize = PageSize;
                    Employers = EmployerPage.Items ?? new List<EmployerDto>();
                    TotalEmployers = EmployerPage.TotalCount;
                    CurrentPage = EmployerPage.Page;
                    TotalPages = EmployerPage.TotalPages;
                    TotalJobs = Employers.Sum(e => e.TotalJobs); 

                    _logger.LogInformation("Loaded {Count} employers, total jobs: {TotalJobs}", Employers.Count, TotalJobs);
                }
                else
                {
                    _logger.LogWarning("Failed to load employers: {Message}", employersResponse.Message);
                    ErrorMessage = employersResponse.Message ?? "Không thể tải danh sách nhà tuyển dụng";
                    Employers = new List<EmployerDto>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employers list");
                ErrorMessage = "Có lỗi xảy ra khi tải danh sách nhà tuyển dụng";
                Employers = new List<EmployerDto>();
            }

            return Page();
        }
    }
}
