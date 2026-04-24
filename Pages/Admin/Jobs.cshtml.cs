using api.DTOs.Admin;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Admin
{
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = "Admin")]
    public class JobsModel : PageModel
    {
        private readonly AdminFrontendService _adminService;
        private readonly ILogger<JobsModel> _logger;

        public JobsModel(AdminFrontendService adminService, ILogger<JobsModel> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        public PagedResult<AdminJobDto>? Jobs { get; set; }
        public string SearchQuery { get; set; } = string.Empty;
        public string StatusFilter { get; set; } = string.Empty; 
        public string SuccessMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public int CurrentPage { get; set; } = 1;

        public async Task<IActionResult> OnGetAsync(int page = 1, string? search = null, string? status = null)
        {
            try
            {
                CurrentPage = page;
                SearchQuery = search ?? string.Empty;
                // Nếu status là null hoặc rỗng hoặc "All" thì để rỗng (không lọc)
                StatusFilter = (string.IsNullOrEmpty(status) || status == "All") ? string.Empty : status;

                var query = new AdminJobQueryParams
                {
                    Page = page,
                    PageSize = 10,
                    Search = SearchQuery,
                    Status = string.IsNullOrEmpty(StatusFilter) ? null : StatusFilter // Truyền null nếu không lọc
                };

                var response = await _adminService.GetAllJobsAsync(query);

                if (response.Success && response.Data != null)
                {
                    Jobs = response.Data;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách tin tuyển dụng";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading jobs");
                ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostDeleteJobAsync(int jobId)
        {
            try
            {
                var response = await _adminService.DeleteJobAsync(jobId);
                if (response.Success)
                {
                    SuccessMessage = response.Message ?? "Đã xóa tin tuyển dụng";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Xóa thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting job");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return RedirectToPage("/Admin/Jobs", new { SearchQuery, StatusFilter, page = 1 });
        }

        public async Task<IActionResult> OnPostApproveJobAsync(int jobId)
        {
            try
            {
                var response = await _adminService.ApproveJobAsync(jobId);
                if (response.Success)
                {
                    SuccessMessage = response.Message ?? "Đã phê duyệt tin tuyển dụng";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Phê duyệt thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving job");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return RedirectToPage("/Admin/Jobs", new { SearchQuery, StatusFilter, page = CurrentPage });
        }

        public async Task<IActionResult> OnPostRejectJobAsync(int jobId, string reason)
        {
            try
            {
                var response = await _adminService.RejectJobAsync(jobId, reason);
                if (response.Success)
                {
                    SuccessMessage = response.Message ?? "Đã từ chối tin tuyển dụng";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Từ chối thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting job");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return RedirectToPage("/Admin/Jobs", new { SearchQuery, StatusFilter, page = CurrentPage });
        }
    }
}