using api.DTOs.Admin;
using api.DTOs.Paging;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace api.Pages.Admin;

[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = "Admin")]
public abstract class AdminUserListPageModel : PageModel
{
    private readonly AdminFrontendService _adminService;
    private readonly ILogger _logger;

    protected AdminUserListPageModel(AdminFrontendService adminService, ILogger logger)
    {
        _adminService = adminService;
        _logger = logger;
    }

    protected abstract string? DefaultRoleFilter { get; }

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

    public List<SelectListItem> RoleOptions { get; protected set; } = new()
    {
        new() { Value = "", Text = "Tất cả" },
        new() { Value = "Admin", Text = "Admin" },
        new() { Value = "Employer", Text = "Nhà tuyển dụng" },
        new() { Value = "Candidate", Text = "Ứng viên" }
    };

    public int ConfirmedCount => Users.Items?.Count(u => u.EmailConfirmed) ?? 0;
    public int LockedCount => Users.Items?.Count(u => u.IsLockedOut) ?? 0;
    public int ProfileReadyCount => Users.Items?.Count(HasExpectedProfile) ?? 0;

    protected virtual bool HasExpectedProfile(AdminUserDto user)
    {
        return DefaultRoleFilter switch
        {
            "Employer" => user.HasEmployerProfile,
            "Candidate" => user.HasCandidateProfile,
            _ => user.HasCandidateProfile || user.HasEmployerProfile
        };
    }

    protected virtual void PrepareRoleFilter()
    {
        if (!string.IsNullOrWhiteSpace(DefaultRoleFilter))
        {
            Role = DefaultRoleFilter;
            RoleOptions = RoleOptions.Where(option => option.Value == DefaultRoleFilter).ToList();
        }
    }

    public virtual async Task<IActionResult> OnGetAsync()
    {
        PrepareRoleFilter();
        if (CurrentPage < 1) CurrentPage = 1;
        if (PageSize < 1) PageSize = 10;
        if (PageSize > 100) PageSize = 100;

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
            }
            else
            {
                ErrorMessage = response.Message ?? "Không thể tải danh sách người dùng";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading admin user list for role {Role}", Role);
            ErrorMessage = "Có lỗi xảy ra khi tải dữ liệu";
        }

        return Page();
    }

    public virtual async Task<IActionResult> OnPostUpdateRoleAsync(string userId, string newRole)
    {
        try
        {
            var response = await _adminService.UpdateUserRoleAsync(userId, newRole);
            SuccessMessage = response.Success ? response.Message ?? "Cập nhật vai trò thành công" : string.Empty;
            ErrorMessage = response.Success ? string.Empty : response.Message ?? "Cập nhật thất bại";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user role");
            ErrorMessage = "Có lỗi xảy ra";
        }

        return RedirectToPage(BuildRouteValues());
    }

    public virtual async Task<IActionResult> OnPostLockoutAsync(string userId, bool lockout)
    {
        try
        {
            var response = await _adminService.LockoutUserAsync(userId, lockout);
            SuccessMessage = response.Success ? response.Message ?? (lockout ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản") : string.Empty;
            ErrorMessage = response.Success ? string.Empty : response.Message ?? "Thao tác thất bại";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling lockout");
            ErrorMessage = "Có lỗi xảy ra";
        }

        return RedirectToPage(BuildRouteValues());
    }

    public virtual async Task<IActionResult> OnPostDeleteAsync(string userId)
    {
        try
        {
            var response = await _adminService.DeleteUserAsync(userId);
            SuccessMessage = response.Success ? response.Message ?? "Đã xóa người dùng" : string.Empty;
            ErrorMessage = response.Success ? string.Empty : response.Message ?? "Xóa thất bại";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user");
            ErrorMessage = "Có lỗi xảy ra";
        }

        return RedirectToPage(BuildRouteValues());
    }

    protected virtual object BuildRouteValues()
    {
        return new
        {
            Search,
            Role = DefaultRoleFilter ?? Role,
            EmailConfirmed,
            page = CurrentPage,
            PageSize
        };
    }
}
