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
    public class CandidatesModel : PageModel
    {
        private readonly AdminFrontendService _adminService;
        private readonly ILogger<CandidatesModel> _logger;

        public CandidatesModel(AdminFrontendService adminService, ILogger<CandidatesModel> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        public PagedResult<AdminCandidateDto>? Candidates { get; set; }
        public string SearchQuery { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(int page = 1, string? search = null)
        {
            try
            {
                SearchQuery = search ?? string.Empty;

                var query = new AdminCandidateQueryParams
                {
                    Page = page,
                    PageSize = 10,
                    Search = SearchQuery
                };

                var response = await _adminService.GetAllCandidatesAsync(query);

                if (response.Success && response.Data != null)
                {
                    Candidates = response.Data;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách ứng viên";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading candidates");
                ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
            }

            return Page();
        }
    }
}