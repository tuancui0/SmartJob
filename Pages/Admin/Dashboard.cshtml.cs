using api.DTOs.Admin;
using api.Helpers;
using api.Services.Frontend;  // ← Dùng Frontend Service
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Admin
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    public class DashboardModel : PageModel
    {
        private readonly AdminFrontendService _adminService;  // ← Frontend AdminService
        private readonly ILogger<DashboardModel> _logger;

        // Inject đúng Frontend AdminService
        public DashboardModel(api.Services.Frontend.AdminFrontendService adminService, ILogger<DashboardModel> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        public AdminDashboardDto? Stats { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var response = await _adminService.GetDashboardStatsAsync();

                if (response.Success && response.Data != null)
                {
                    Stats = response.Data;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải thống kê";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
            }

            return Page();
        }
    }
}