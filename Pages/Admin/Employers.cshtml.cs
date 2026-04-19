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
    public class EmployersModel : PageModel
    {
        private readonly AdminFrontendService _adminService;
        private readonly ILogger<EmployersModel> _logger;

        public EmployersModel(AdminFrontendService adminService, ILogger<EmployersModel> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        public PagedResult<AdminEmployerDto>? Employers { get; set; }
        public string SearchQuery { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(int page = 1, string? search = null)
        {
            try
            {
                SearchQuery = search ?? string.Empty;

                var query = new AdminEmployerQueryParams
                {
                    Page = page,
                    PageSize = 10,
                    Search = SearchQuery
                };

                var response = await _adminService.GetAllEmployersAsync(query);

                if (response.Success && response.Data != null)
                {
                    Employers = response.Data;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách nhà tuyển dụng";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employers");
                ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
            }

            return Page();
        }
    }
}
