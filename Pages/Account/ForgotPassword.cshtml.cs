using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace api.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(AccountService accountService, ILogger<ForgotPasswordModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string Email { get; set; } = string.Empty;
        }

        public string SuccessMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsSubmitted { get; set; }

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
                var response = await _accountService.ForgotPasswordAsync(Input.Email);
                
                if (response.Success)
                {
                    IsSubmitted = true;
                    SuccessMessage = "Nếu email tồn tại trong hệ thống, bạn sẽ nhận được hướng dẫn đặt lại mật khẩu.";
                    _logger.LogInformation("Forgot password requested for email: {Email}", Input.Email);
                }
                else
                {
                    ErrorMessage = response.Message ?? "Có lỗi xảy ra. Vui lòng thử lại sau.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in forgot password for email: {Email}", Input.Email);
                ErrorMessage = "Có lỗi xảy ra. Vui lòng thử lại sau.";
            }

            return Page();
        }
    }
}