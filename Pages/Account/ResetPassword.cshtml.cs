using api.DTOs.Accounts;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace api.Pages.Account
{
    public class ResetPasswordModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<ResetPasswordModel> _logger;

        public ResetPasswordModel(AccountService accountService, ILogger<ResetPasswordModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Token { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Email { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Vui long nhap mat khau moi")]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Mat khau phai co it nhat 6 ky tu")]
            [DataType(DataType.Password)]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui long xac nhan mat khau")]
            [Compare("NewPassword", ErrorMessage = "Mat khau xac nhan khong khop")]
            [DataType(DataType.Password)]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public string SuccessMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsSubmitted { get; set; }
        public bool IsInvalidToken { get; set; }

        public void OnGet()
        {
            if (string.IsNullOrEmpty(Token) || string.IsNullOrEmpty(Email))
            {
                IsInvalidToken = true;
                ErrorMessage = "Link dat lai mat khau khong hop le hoac da het han.";
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrEmpty(Token))
            {
                Token = Request.Form["Token"].ToString();
                if (string.IsNullOrEmpty(Token))
                    Token = Request.Query["token"].ToString();
            }

            if (string.IsNullOrEmpty(Email))
            {
                Email = Request.Form["Email"].ToString();
                if (string.IsNullOrEmpty(Email))
                    Email = Request.Query["email"].ToString();
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (string.IsNullOrEmpty(Token) || string.IsNullOrEmpty(Email))
            {
                ErrorMessage = "Token hoac email khong hop le.";
                return Page();
            }

            try
            {
                var request = new ResetPasswordRequest
                {
                    Email = Email,
                    Token = Token,
                    NewPassword = Input.NewPassword
                };

                var response = await _accountService.ResetPasswordAsync(request);

                if (response.Success)
                {
                    IsSubmitted = true;
                    SuccessMessage = "Dat lai mat khau thanh cong! Ban co the dang nhap voi mat khau moi.";
                    _logger.LogInformation("Password reset successful for email: {Email}", Email);
                }
                else
                {
                    ErrorMessage = response.Message ?? "Co loi xay ra. Vui long thu lai sau.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password for email: {Email}", Email);
                ErrorMessage = "Co loi xay ra. Vui long thu lai sau.";
            }

            return Page();
        }
    }
}
