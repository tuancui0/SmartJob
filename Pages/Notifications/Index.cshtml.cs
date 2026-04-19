using api.DTOs.Notification;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Notifications
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}")]
    public class IndexModel : PageModel
    {
        private readonly NotificationService _notificationService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(NotificationService notificationService, ILogger<IndexModel> logger)
        {
            _notificationService = notificationService;
            _logger = logger;
        }

        public List<NotificationDto> Notifications { get; set; } = new();
        public int UnreadCount { get; set; }

        [BindProperty(SupportsGet = true)]
        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 20;
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            // Validate and normalize page parameters
            if (PageNumber < 1) PageNumber = 1;
            if (PageSize < 1) PageSize = 20;

            var response = await _notificationService.GetMyNotificationsAsync(PageNumber, PageSize);
            if (response.Success && response.Data != null)
            {
                Notifications = response.Data.Items ?? new List<NotificationDto>();
                PageNumber = response.Data.Page < 1 ? PageNumber : response.Data.Page;
                PageSize = response.Data.PageSize < 1 ? PageSize : response.Data.PageSize;
                TotalPages = response.Data.TotalPages;
                TotalCount = response.Data.TotalCount;
            }

            var unreadResponse = await _notificationService.GetUnreadCountAsync();
            if (unreadResponse.Success)
            {
                UnreadCount = unreadResponse.Data;
            }

            return Page();
        }

        public async Task<IActionResult> OnPostReadAsync(int id)
        {
            var result = await _notificationService.MarkAsReadAsync(id);
            if (!result.Success)
            {
                _logger.LogWarning("MarkAsRead failed: {Message}", result.Message);
            }

            return RedirectToPage(new { PageNumber });
        }

        public async Task<IActionResult> OnPostReadAllAsync()
        {
            var result = await _notificationService.MarkAllAsReadAsync();
            if (!result.Success)
            {
                _logger.LogWarning("MarkAllAsRead failed: {Message}", result.Message);
            }

            return RedirectToPage(new { PageNumber });
        }
    }
}
