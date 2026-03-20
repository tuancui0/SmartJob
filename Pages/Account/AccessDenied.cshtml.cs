using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Account
{
    public class AccessDeniedModel : PageModel
    {
        private readonly ILogger<AccessDeniedModel> _logger;

        public AccessDeniedModel(ILogger<AccessDeniedModel> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
            _logger.LogInformation("User accessed Access Denied page");
            
            // Log thông tin user nếu có
            if (User.Identity?.IsAuthenticated == true)
            {
                var roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value);
                _logger.LogWarning("Access denied for user {UserName} with roles: {Roles}", 
                    User.Identity.Name, string.Join(", ", roles));
            }
        }
    }
}