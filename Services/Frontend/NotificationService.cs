using System.Text.Json;
using api.DTOs.Notification;
using api.DTOs.Paging;
using api.Helpers;
using Microsoft.AspNetCore.Http;

namespace api.Services.Frontend
{
    public class NotificationService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<NotificationService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public NotificationService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<NotificationService> logger)
        {
            _httpClient = httpClientFactory.CreateClient("ApiClient");
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
        }

        private void AddAuthorizationHeader()
        {
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["AccessToken"];
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<ApiResponse<PagedResult<NotificationDto>>> GetMyNotificationsAsync(int page = 1, int pageSize = 20)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 20;
                if (pageSize > 100) pageSize = 100;

                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync($"/api/notifications?page={page}&pageSize={pageSize}");
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<PagedResult<NotificationDto>>
                    {
                        Success = false,
                        Message = $"API error: {response.StatusCode}"
                    };
                }

                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                if (root.TryGetProperty("data", out var firstData) &&
                    firstData.TryGetProperty("data", out var secondData))
                {
                    var result = JsonSerializer.Deserialize<PagedResult<NotificationDto>>(secondData.ToString(), _jsonOptions);
                    return new ApiResponse<PagedResult<NotificationDto>>
                    {
                        Success = true,
                        Data = result
                    };
                }

                // Fallback: API may return a single data layer
                if (root.TryGetProperty("data", out var directData) &&
                    directData.ValueKind == JsonValueKind.Object &&
                    directData.TryGetProperty("items", out _))
                {
                    var result = JsonSerializer.Deserialize<PagedResult<NotificationDto>>(directData.ToString(), _jsonOptions);
                    return new ApiResponse<PagedResult<NotificationDto>>
                    {
                        Success = true,
                        Data = result
                    };
                }

                return new ApiResponse<PagedResult<NotificationDto>>
                {
                    Success = false,
                    Message = "Cannot parse response"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetMyNotificationsAsync");
                return new ApiResponse<PagedResult<NotificationDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<int>> GetUnreadCountAsync()
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync("/api/notifications/unread-count");
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<int> { Success = false, Data = 0 };
                }

                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var firstData) &&
                    firstData.TryGetProperty("data", out var secondData))
                {
                    return new ApiResponse<int> { Success = true, Data = secondData.GetInt32() };
                }

                return new ApiResponse<int> { Success = false, Data = 0 };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetUnreadCountAsync");
                return new ApiResponse<int> { Success = false, Data = 0, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> MarkAsReadAsync(int notificationId)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.PostAsync($"/api/notifications/{notificationId}/read", null);
                return response.IsSuccessStatusCode
                    ? new ApiResponse { Success = true }
                    : new ApiResponse { Success = false, Message = $"API error: {response.StatusCode}" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MarkAsReadAsync");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> MarkAllAsReadAsync()
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.PostAsync("/api/notifications/read-all", null);
                return response.IsSuccessStatusCode
                    ? new ApiResponse { Success = true }
                    : new ApiResponse { Success = false, Message = $"API error: {response.StatusCode}" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MarkAllAsReadAsync");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
