using api.DTOs.Accounts;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(AccountService accountService, ILogger<RegisterModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        public string ErrorMessage { get; set; } = string.Empty;

        public void OnGet()
        {
        }
    }
}