using api.DTOs.Admin;
using api.DTOs.Paging;
using api.Helpers;
using System.Text.Json;

namespace api.Services.Frontend
{
    public class AdminFrontendService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AdminFrontendService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public AdminFrontendService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<AdminFrontendService> logger)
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
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return;

            var token = httpContext.Request.Cookies["AccessToken"];
            if (!string.IsNullOrEmpty(token))
            {
                if (_httpClient.DefaultRequestHeaders.Contains("Authorization"))
                    _httpClient.DefaultRequestHeaders.Remove("Authorization");

                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<ApiResponse<AdminDashboardDto>> GetDashboardStatsAsync()
        {
            _logger.LogInformation("========== START GetDashboardStatsAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/admin/dashboard";

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Cấu trúc: data.data.data
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData) &&
                        secondData.TryGetProperty("data", out var thirdData))
                    {
                        var stats = JsonSerializer.Deserialize<AdminDashboardDto>(thirdData.ToString(), _jsonOptions);
                        return new ApiResponse<AdminDashboardDto>
                        {
                            Success = true,
                            Data = stats,
                            Message = "Lấy thống kê thành công"
                        };
                    }
                }

                return new ApiResponse<AdminDashboardDto> { Success = false, Message = "Không thể lấy thống kê" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard stats");
                return new ApiResponse<AdminDashboardDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<AdminUserDto>>> GetUsersAsync(AdminUserQueryParams query)
{
    try
    {
        AddAuthorizationHeader();
        var queryString = $"?page={query.Page}&pageSize={query.PageSize}";
        if (!string.IsNullOrEmpty(query.Search)) queryString += $"&search={Uri.EscapeDataString(query.Search)}";
        if (!string.IsNullOrEmpty(query.Role)) queryString += $"&role={query.Role}";
        if (query.EmailConfirmed.HasValue) queryString += $"&emailConfirmed={query.EmailConfirmed.Value}";
        if (!string.IsNullOrEmpty(query.SortBy)) queryString += $"&sortBy={query.SortBy}";

        var response = await _httpClient.GetAsync($"/api/admin/users{queryString}");
        var content = await response.Content.ReadAsStringAsync();

        _logger.LogInformation("GetUsers Response: {Content}", content);

        if (response.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            // Cấu trúc: data.data.data
            if (root.TryGetProperty("data", out var firstData) &&
                firstData.TryGetProperty("data", out var secondData) &&
                secondData.TryGetProperty("data", out var thirdData))
            {
                var result = JsonSerializer.Deserialize<PagedResult<AdminUserDto>>(thirdData.ToString(), _jsonOptions);
                return new ApiResponse<PagedResult<AdminUserDto>>
                {
                    Success = true,
                    Data = result,
                    Message = "Lấy danh sách người dùng thành công"
                };
            }
        }

        return new ApiResponse<PagedResult<AdminUserDto>> { Success = false };
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error getting users");
        return new ApiResponse<PagedResult<AdminUserDto>> { Success = false, Message = ex.Message };
    }
}

        public async Task<ApiResponse> UpdateUserRoleAsync(string userId, string role)
        {
            try
            {
                AddAuthorizationHeader();
                var url = $"/api/admin/users/{userId}/role";
                var payload = new { Role = role };

                var response = await _httpClient.PutAsJsonAsync(url, payload);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var success = secondData.TryGetProperty("success", out var s) && s.GetBoolean();
                        var message = secondData.TryGetProperty("message", out var m) ? m.GetString() : "";

                        return new ApiResponse { Success = success, Message = message ?? "" };
                    }
                }

                return new ApiResponse { Success = false, Message = "Cập nhật thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user role");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> LockoutUserAsync(string userId, bool lockout)
        {
            try
            {
                AddAuthorizationHeader();
                var url = $"/api/admin/users/{userId}/lockout";
                var payload = lockout;

                var response = await _httpClient.PutAsJsonAsync(url, payload);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var success = secondData.TryGetProperty("success", out var s) && s.GetBoolean();
                        var message = secondData.TryGetProperty("message", out var m) ? m.GetString() : "";

                        return new ApiResponse { Success = success, Message = message ?? "" };
                    }
                }

                return new ApiResponse { Success = false, Message = "Thao tác thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error locking/unlocking user");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> DeleteUserAsync(string userId)
        {
            try
            {
                AddAuthorizationHeader();
                var url = $"/api/admin/users/{userId}";

                var response = await _httpClient.DeleteAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var success = secondData.TryGetProperty("success", out var s) && s.GetBoolean();
                        var message = secondData.TryGetProperty("message", out var m) ? m.GetString() : "";

                        return new ApiResponse { Success = success, Message = message ?? "" };
                    }
                }

                return new ApiResponse { Success = false, Message = "Xóa thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }
    }
}