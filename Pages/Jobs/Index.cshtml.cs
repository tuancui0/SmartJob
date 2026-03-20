// Pages/Jobs/Index.cshtml.cs
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace api.Pages.Jobs
{
    public class IndexModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(JobService jobService, ILogger<IndexModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public PagedResult<JobListDto> Jobs { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string? Keyword { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Location { get; set; }

        [BindProperty(SupportsGet = true)]
        public decimal? SalaryMin { get; set; }

        [BindProperty(SupportsGet = true)]
        public decimal? SalaryMax { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? JobType { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? ExperienceLevel { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Sort { get; set; } = "latest";

        [BindProperty(SupportsGet = true)]
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 6;

        public List<SelectListItem> JobTypes { get; set; } = new()
        {
            new SelectListItem { Value = "Full-time", Text = "Toàn thời gian" },
            new SelectListItem { Value = "Part-time", Text = "Bán thời gian" },
            new SelectListItem { Value = "Contract", Text = "Hợp đồng" },
            new SelectListItem { Value = "Internship", Text = "Thực tập" },
            new SelectListItem { Value = "Remote", Text = "Remote" }
        };

        public List<SelectListItem> ExperienceLevels { get; set; } = new()
        {
            new SelectListItem { Value = "Entry", Text = "Mới tốt nghiệp" },
            new SelectListItem { Value = "Junior", Text = "Dưới 1 năm" },
            new SelectListItem { Value = "Mid-level", Text = "2-3 năm" },
            new SelectListItem { Value = "Senior", Text = "4-6 năm" },
            new SelectListItem { Value = "Lead", Text = "Trên 6 năm" }
        };

        public List<SelectListItem> SortOptions { get; set; } = new()
        {
            new SelectListItem { Value = "latest", Text = "Mới nhất" },
            new SelectListItem { Value = "salary_desc", Text = "Lương cao nhất" },
            new SelectListItem { Value = "views_desc", Text = "Xem nhiều nhất" }
        };

        [BindProperty(SupportsGet = true)]
        public int? EmployerId { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var response = await _jobService.GetPublicJobsAsync(
                    Keyword, Location, SalaryMin, SalaryMax,
                    JobType, ExperienceLevel, Sort, Page, PageSize,
                    employerId: EmployerId // Thêm tham số này
                );

                if (response.Success)
                {
                    Jobs = response.Data ?? new PagedResult<JobListDto>();

                    if (EmployerId.HasValue && Jobs.Items.Any())
                    {
                        ViewData["Title"] = $"Việc làm tại {Jobs.Items.First().CompanyName}";
                    }
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách việc làm";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải trang danh sách job");
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }

            return Page();
        }
    }
}