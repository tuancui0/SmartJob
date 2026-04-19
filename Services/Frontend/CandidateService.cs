using api.DTOs.CandidateProfile;
using api.Helpers;
using System.Text.Json;

namespace api.Services.Frontend
{
    public class CandidateService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<CandidateService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public CandidateService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<CandidateService> logger)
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

        private static CandidateProfileDto? NormalizeCandidate(CandidateProfileDto? profile)
        {
            if (profile == null) return null;
            profile.AvatarUrl = MediaPathHelper.Normalize(profile.AvatarUrl);
            return profile;
        }

        public async Task<ApiResponse<CandidateProfileDto>> GetCurrentCandidateProfileAsync()
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync("/api/candidate-profiles/profile/current");
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("GetCurrentCandidateProfileAsync - Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("GetCurrentCandidateProfileAsync - Content: {Content}", content);

                // Kiểm tra nếu response là HTML (redirect về login)
                if (!string.IsNullOrEmpty(content) && content.TrimStart().StartsWith("<"))
                {
                    _logger.LogError("API returned HTML instead of JSON. Token may be invalid.");
                    return new ApiResponse<CandidateProfileDto>
                    {
                        Success = false,
                        Message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại."
                    };
                }

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Cấu trúc: data.data
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var profile = NormalizeCandidate(JsonSerializer.Deserialize<CandidateProfileDto>(secondData.ToString(), _jsonOptions));
                        return new ApiResponse<CandidateProfileDto>
                        {
                            Success = true,
                            Data = profile,
                            Message = "Lấy thông tin thành công"
                        };
                    }
                }

                return new ApiResponse<CandidateProfileDto> { Success = false, Message = "Không thể lấy thông tin" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCurrentCandidateProfileAsync");
                return new ApiResponse<CandidateProfileDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<CandidateProfileDto>> UpdateCandidateProfileAsync(UpdateCandidateProfileDto dto)
        {
            try
            {
                AddAuthorizationHeader();
                var jsonData = JsonSerializer.Serialize(dto, _jsonOptions);
                _logger.LogInformation("UpdateCandidateProfileAsync - Request JSON: {JsonData}", jsonData);
                var response = await _httpClient.PutAsJsonAsync("/api/candidate-profiles/profile/current", dto);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("UpdateCandidateProfileAsync - Status: {StatusCode}", response.StatusCode);
                _logger.LogInformation("UpdateCandidateProfileAsync - Response Content: {Content}", content);
                Console.WriteLine($"=== Request JSON: {jsonData}");
                Console.WriteLine($"=== Response Status: {response.StatusCode}");
                Console.WriteLine($"=== Response Content: {content}");
                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Cấu trúc: data.data.data (3 lớp)
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData) &&
                        secondData.TryGetProperty("data", out var thirdData))
                    {
                        var profile = NormalizeCandidate(JsonSerializer.Deserialize<CandidateProfileDto>(thirdData.ToString(), _jsonOptions));
                        if (profile != null)
                        {
                            return new ApiResponse<CandidateProfileDto>
                            {
                                Success = true,
                                Data = profile,
                                Message = "Cập nhật thông tin thành công"
                            };
                        }
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    // Log chi tiết lỗi 400
                    _logger.LogError("BadRequest response: {Content}", content);

                    // Thử parse lỗi từ response
                    try
                    {
                        using var doc = JsonDocument.Parse(content);
                        var root = doc.RootElement;

                        var message = root.TryGetProperty("message", out var msg) ? msg.GetString() : "";
                        var errors = root.TryGetProperty("errors", out var errs) ? errs.ToString() : "";

                        return new ApiResponse<CandidateProfileDto>
                        {
                            Success = false,
                            Message = !string.IsNullOrEmpty(message) ? message : "Dữ liệu không hợp lệ",
                            Errors = !string.IsNullOrEmpty(errors) ? new List<string> { errors } : null
                        };
                    }
                    catch
                    {
                        return new ApiResponse<CandidateProfileDto>
                        {
                            Success = false,
                            Message = content.Length > 200 ? content.Substring(0, 200) : content
                        };
                    }
                }

                return new ApiResponse<CandidateProfileDto> { Success = false, Message = "Cập nhật thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateCandidateProfileAsync");
                return new ApiResponse<CandidateProfileDto> { Success = false, Message = ex.Message };
            }
        }
    }
}
