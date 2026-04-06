using api.DTOs.Accounts;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace api.Pages.Account
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}")]
    public class ChangePasswordModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<ChangePasswordModel> _logger;

        public ChangePasswordModel(AccountService accountService, ILogger<ChangePasswordModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string SuccessMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;

        public class InputModel
        {
            [Required(ErrorMessage = "Vui long nhap mat khau hien tai")]
            [DataType(DataType.Password)]
            public string CurrentPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui long nhap mat khau moi")]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Mat khau phai co it nhat 6 ky tu")]
            [DataType(DataType.Password)]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui long xac nhan mat khau moi")]
            [Compare("NewPassword", ErrorMessage = "Mat khau xac nhan khong khop")]
            [DataType(DataType.Password)]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var request = new ChangePasswordRequest
                {
                    CurrentPassword = Input.CurrentPassword,
                    NewPassword = Input.NewPassword,
                    ConfirmPassword = Input.ConfirmPassword
                };

                var response = await _accountService.ChangePasswordAsync(request);

                if (response.Success)
                {
                    SuccessMessage = "Doi mat khau thanh cong.";
                    Input = new InputModel();
                    ModelState.Clear();
                    return Page();
                }

                ErrorMessage = response.Message ?? "Khong the doi mat khau.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                ErrorMessage = "Co loi xay ra khi doi mat khau.";
            }

            return Page();
        }
    }
}
