using api.DTOs.Admin;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace api.Pages.Admin
{
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = "Admin")]
    public class UsersModel : PageModel
    {
        private readonly AdminFrontendService _adminService;
        private readonly ILogger<UsersModel> _logger;

        public UsersModel(AdminFrontendService adminService, ILogger<UsersModel> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        public PagedResult<AdminUserDto> Users { get; set; } = new();
        [TempData]
        public string ErrorMessage { get; set; } = string.Empty;

        [TempData]
        public string SuccessMessage { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Role { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool? EmailConfirmed { get; set; }

        [BindProperty(SupportsGet = true, Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [BindProperty(SupportsGet = true)]
        public int PageSize { get; set; } = 10;

        public List<SelectListItem> RoleOptions { get; set; } = new()
        {
            new SelectListItem { Value = "", Text = "Tất cả" },
            new SelectListItem { Value = "Admin", Text = "Admin" },
            new SelectListItem { Value = "Employer", Text = "Nhà tuyển dụng" },
            new SelectListItem { Value = "Candidate", Text = "Ứng viên" }
        };

        public async Task<IActionResult> OnGetAsync()
        {
            // Validate and normalize page parameters
            if (CurrentPage < 1) CurrentPage = 1;
            if (PageSize < 1) PageSize = 10;

            try
            {
                var query = new AdminUserQueryParams
                {
                    Search = Search,
                    Role = Role,
                    EmailConfirmed = EmailConfirmed,
                    Page = CurrentPage,
                    PageSize = PageSize,
                    SortBy = "createdAt"
                };

                var response = await _adminService.GetUsersAsync(query);

                if (response.Success && response.Data != null)
                {
                    Users = response.Data;

                    // Fallback if API returned invalid page data
                    if (Users.Page < 1) Users.Page = CurrentPage;
                    if (Users.PageSize < 1) Users.PageSize = PageSize;
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải danh sách người dùng";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users");
                ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostUpdateRoleAsync(string userId, string newRole)
        {
            try
            {
                var response = await _adminService.UpdateUserRoleAsync(userId, newRole);
                if (response.Success)
                {
                    SuccessMessage = response.Message ?? "Cập nhật vai trò thành công";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Cập nhật thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user role");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return RedirectToPage("/Admin/Users", new { Search, Role, EmailConfirmed, page = CurrentPage, PageSize });
        }

        public async Task<IActionResult> OnPostLockoutAsync(string userId, bool lockout)
        {
            try
            {
                var response = await _adminService.LockoutUserAsync(userId, lockout);
                if (response.Success)
                {
                    SuccessMessage = response.Message ?? (lockout ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản");
                }
                else
                {
                    ErrorMessage = response.Message ?? "Thao tác thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling lockout");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return RedirectToPage("/Admin/Users", new { Search, Role, EmailConfirmed, page = CurrentPage, PageSize });
        }

        public async Task<IActionResult> OnPostDeleteAsync(string userId)
        {
            try
            {
                var response = await _adminService.DeleteUserAsync(userId);
                if (response.Success)
                {
                    SuccessMessage = response.Message ?? "Đã xóa người dùng";
                }
                else
                {
                    ErrorMessage = response.Message ?? "Xóa thất bại";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return RedirectToPage("/Admin/Users", new { Search, Role, EmailConfirmed, page = CurrentPage, PageSize });
        }
    }
}
