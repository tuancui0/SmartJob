using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
namespace api.Pages.Account
{
    public class LogoutModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<LogoutModel> _logger;

        public LogoutModel(AccountService accountService, ILogger<LogoutModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        // Pages/Account/Logout.cshtml.cs
        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                _logger.LogInformation("User logging out");

                // Gọi API logout (không quan trọng thành công hay thất bại)
                await _accountService.LogoutAsync();

                // Xóa session
                HttpContext.Session.Clear();

                // Xóa cookies
                Response.Cookies.Delete("AccessToken");
                Response.Cookies.Delete("RefreshToken");
                Response.Cookies.Delete(".SmartJob.Session");
                Response.Cookies.Delete(".SmartJob.Auth");

                // Đăng xuất khỏi authentication
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                _logger.LogInformation("Logout successful");

                return RedirectToPage("/Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");

                // Vẫn xóa session và cookies
                HttpContext.Session.Clear();
                Response.Cookies.Delete("AccessToken");
                Response.Cookies.Delete("RefreshToken");
                Response.Cookies.Delete(".SmartJob.Session");
                Response.Cookies.Delete(".SmartJob.Auth");

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                return RedirectToPage("/Index");
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            return await OnGetAsync();
        }
    }
}