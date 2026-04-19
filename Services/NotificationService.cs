using api.Data;
using api.DTOs.Notification;
using api.DTOs.Paging;
using api.Helpers;
using api.Models;
using Microsoft.EntityFrameworkCore;

namespace api.Services
{
    public class NotificationService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(ApplicationDBContext context, ILogger<NotificationService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task CreateAsync(
            string userId,
            string title,
            string message,
            string type = "System",
            string? actionUrl = null)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            var notification = new Notification
            {
                UserId = userId,
                Title = title.Trim(),
                Message = message.Trim(),
                Type = string.IsNullOrWhiteSpace(type) ? "System" : type.Trim(),
                ActionUrl = actionUrl,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
        }

        public async Task<ApiResponse<PagedResult<NotificationDto>>> GetByUserAsync(string userId, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    ActionUrl = n.ActionUrl,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    ReadAt = n.ReadAt
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<NotificationDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lay danh sach thong bao thanh cong",
                Data = new PagedResult<NotificationDto>(items, totalCount, page, pageSize)
            };
        }

        public async Task<ApiResponse<int>> GetUnreadCountAsync(string userId)
        {
            var count = await _context.Notifications
                .AsNoTracking()
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            return new ApiResponse<int>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lay so thong bao chua doc thanh cong",
                Data = count
            };
        }

        public async Task<ApiResponse> MarkAsReadAsync(string userId, int notificationId)
        {
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

            if (notification == null)
            {
                return new ApiResponse
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Khong tim thay thong bao"
                };
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return new ApiResponse
            {
                StatusCode = 200,
                Success = true,
                Message = "Da danh dau da doc"
            };
        }

        public async Task<ApiResponse> MarkAllAsReadAsync(string userId)
        {
            var unreadNotifications = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            if (unreadNotifications.Count == 0)
            {
                return new ApiResponse
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Khong co thong bao chua doc"
                };
            }

            var now = DateTime.UtcNow;
            foreach (var item in unreadNotifications)
            {
                item.IsRead = true;
                item.ReadAt = now;
            }

            await _context.SaveChangesAsync();

            return new ApiResponse
            {
                StatusCode = 200,
                Success = true,
                Message = "Da danh dau tat ca la da doc"
            };
        }

        public async Task<ApiResponse> DeleteAsync(string userId, int notificationId)
        {
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

            if (notification == null)
            {
                return new ApiResponse
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Khong tim thay thong bao"
                };
            }

            _context.Notifications.Remove(notification);
            await _context.SaveChangesAsync();

            return new ApiResponse
            {
                StatusCode = 200,
                Success = true,
                Message = "Da xoa thong bao"
            };
        }
    }
}
