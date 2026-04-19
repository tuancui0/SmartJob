using api.DTOs.Job;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace api.Pages.Employer
{
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Employer")]    
    public class JobApplicantsModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<JobApplicantsModel> _logger;

        public JobApplicantsModel(JobService jobService, ILogger<JobApplicantsModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public PagedResult<JobApplicationDto> Applications { get; set; } = new();
        
        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }
        
        [BindProperty(SupportsGet = true)]
        public string? Sort { get; set; } = "applied_date_desc";
        
        [BindProperty(SupportsGet = true, Name = "page")]
        public int CurrentPage { get; set; } = 1;
        
        [BindProperty(SupportsGet = true)]
        public int PageSize { get; set; } = 10;
        
        public List<SelectListItem> StatusOptions { get; set; } = new()
        {
            new SelectListItem { Value = "", Text = "Tất cả" },
            new SelectListItem { Value = "Pending", Text = "Chờ xét duyệt" },
            new SelectListItem { Value = "Reviewed", Text = "Đã xem" },
            new SelectListItem { Value = "Interviewed", Text = "Đã phỏng vấn" },
            new SelectListItem { Value = "Accepted", Text = "Chấp nhận" },
            new SelectListItem { Value = "Rejected", Text = "Từ chối" }
        };
        
        public List<SelectListItem> SortOptions { get; set; } = new()
        {
            new SelectListItem { Value = "applied_date_desc", Text = "Mới nhất" },
            new SelectListItem { Value = "applied_date_asc", Text = "Cũ nhất" },
            new SelectListItem { Value = "name_asc", Text = "Tên A-Z" },
            new SelectListItem { Value = "name_desc", Text = "Tên Z-A" }
        };
        
        public string ErrorMessage { get; set; } = string.Empty;
        
        public async Task<IActionResult> OnGetAsync(int id)
        {
            JobId = id;
            if (CurrentPage < 1) CurrentPage = 1;
            if (PageSize < 1) PageSize = 10;
            if (PageSize > 100) PageSize = 100;
            
            try
            {
                // Lấy thông tin job
                var jobResponse = await _jobService.GetJobDetailAsync(id);
                if (jobResponse.Success && jobResponse.Data != null)
                {
                    JobTitle = jobResponse.Data.Title;
                }
                
                // Lấy danh sách ứng viên
                var response = await _jobService.GetJobApplicantsAsync(
                    jobId: id,
                    status: Status,
                    sort: Sort,
                    page: CurrentPage,
                    pageSize: PageSize
                );
                
                if (response.Success && response.Data != null)
                {
                    Applications = response.Data;
                    if (Applications.Page < 1) Applications.Page = CurrentPage;
                    if (Applications.PageSize < 1) Applications.PageSize = PageSize;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách ứng viên";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading applicants for job {JobId}", id);
                ErrorMessage = "Có lỗi xảy ra khi tải danh sách ứng viên";
            }
            
            return Page();
        }
        
        public async Task<IActionResult> OnPostUpdateStatusAsync(int id, int applicationId, string newStatus, string? feedback)
        {
            try
            {
                var response = await _jobService.UpdateApplicationStatusAsync(applicationId, newStatus, feedback);
                
                if (response.Success)
                {
                    TempData["SuccessMessage"] = "Cập nhật trạng thái thành công";
                }
                else
                {
                    TempData["ErrorMessage"] = response.Message ?? "Cập nhật thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating application status");
                TempData["ErrorMessage"] = "Có lỗi xảy ra";
            }
            
            return RedirectToPage(new { id, Status, Sort, page = CurrentPage, PageSize });
        }
    }
}
