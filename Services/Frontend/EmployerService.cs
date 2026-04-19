using api.DTOs.Employer;
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Helpers;
using System.Text.Json;

namespace api.Services.Frontend
{
    public class EmployerService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<EmployerService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public EmployerService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<EmployerService> logger)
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

        private static EmployerDto? NormalizeEmployer(EmployerDto? employer)
        {
            if (employer == null) return null;
            employer.CompanyLogo = MediaPathHelper.Normalize(employer.CompanyLogo);
            return employer;
        }

       public async Task<ApiResponse<List<EmployerDto>>> GetTopEmployersAsync(int count = 6)
{
    try
    {
        var response = await _httpClient.GetAsync($"/api/employer/top?count={count}");
        var content = await response.Content.ReadAsStringAsync();

        _logger.LogInformation("GetTopEmployersAsync Response: {Content}", content);

        if (response.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            // Cấu trúc response từ API của bạn: { "statusCode": 200, "success": true, "data": [...] }
            if (root.TryGetProperty("data", out var dataArray))
            {
                if (dataArray.ValueKind == JsonValueKind.Array)
                {
                    var employers = JsonSerializer.Deserialize<List<EmployerDto>>(dataArray.ToString(), _jsonOptions)
                        ?.Select(NormalizeEmployer)
                        .Where(e => e != null)
                        .Cast<EmployerDto>()
                        .ToList();
                    return new ApiResponse<List<EmployerDto>>
                    {
                        Success = true,
                        Data = employers ?? new List<EmployerDto>()
                    };
                }
            }
        }

        return new ApiResponse<List<EmployerDto>> { Success = false };
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error in GetTopEmployersAsync");
        return new ApiResponse<List<EmployerDto>> { Success = false, Message = ex.Message };
    }
}

        public async Task<ApiResponse<EmployerDto>> GetEmployerByIdAsync(int id)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/employer/{id}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var employer = NormalizeEmployer(JsonSerializer.Deserialize<EmployerDto>(secondData.ToString(), _jsonOptions));
                        return new ApiResponse<EmployerDto>
                        {
                            Success = true,
                            Data = employer
                        };
                    }
                }

                return new ApiResponse<EmployerDto> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in GetEmployerByIdAsync for id {id}");
                return new ApiResponse<EmployerDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<EmployerDto>> GetCurrentEmployerInfoAsync()
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync("/api/employer/current");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var employer = NormalizeEmployer(JsonSerializer.Deserialize<EmployerDto>(secondData.ToString(), _jsonOptions));
                        return new ApiResponse<EmployerDto>
                        {
                            Success = true,
                            Data = employer,
                            Message = "Lấy thông tin thành công"
                        };
                    }
                }

                return new ApiResponse<EmployerDto> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCurrentEmployerInfoAsync");
                return new ApiResponse<EmployerDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<EmployerDto>> UpdateEmployerProfileAsync(UpdateEmployerDto dto)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.PutAsJsonAsync("/api/employer/current", dto);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var employer = NormalizeEmployer(JsonSerializer.Deserialize<EmployerDto>(secondData.ToString(), _jsonOptions));
                        return new ApiResponse<EmployerDto>
                        {
                            Success = true,
                            Data = employer,
                            Message = "Cập nhật thông tin thành công"
                        };
                    }
                }

                return new ApiResponse<EmployerDto> { Success = false, Message = "Cập nhật thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateEmployerProfileAsync");
                return new ApiResponse<EmployerDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<EmployerDto>>> GetAllEmployersAsync(string? search = null, int page = 1, int pageSize = 12)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 12;
                if (pageSize > 100) pageSize = 100;

                var query = $"?search={Uri.EscapeDataString(search ?? "")}&page={page}&pageSize={pageSize}";
                var response = await _httpClient.GetAsync($"/api/employer{query}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var paged = JsonSerializer.Deserialize<PagedResult<EmployerDto>>(secondData.ToString(), _jsonOptions);
                        if (paged?.Items != null)
                        {
                            paged.Items = paged.Items
                                .Select(NormalizeEmployer)
                                .Where(e => e != null)
                                .Cast<EmployerDto>()
                                .ToList();
                        }

                        return new ApiResponse<PagedResult<EmployerDto>>
                        {
                            Success = true,
                            Data = paged ?? new PagedResult<EmployerDto>()
                        };
                    }
                }

                return new ApiResponse<PagedResult<EmployerDto>> { Success = false, Data = new PagedResult<EmployerDto>() };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAllEmployersAsync");
                return new ApiResponse<PagedResult<EmployerDto>> { Success = false, Message = ex.Message, Data = new PagedResult<EmployerDto>() };
            }
        }
        public async Task<ApiResponse<JobApplicationDetailDto>> GetApplicationDetailAsync(int applicationId)
        {
            _logger.LogInformation("========== START GetApplicationDetailAsync for Application ID: {ApplicationId} ==========", applicationId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/employer/applications/{applicationId}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<JobApplicationDetailDto>>(content, _jsonOptions);
                    _logger.LogInformation("Application detail retrieved for candidate: {CandidateName}", result?.Data?.CandidateName);
                    return result ?? new ApiResponse<JobApplicationDetailDto> { Success = false };
                }
                else
                {
                    _logger.LogError("Get application detail failed: {StatusCode} - {Content}", response.StatusCode, content);
                    return new ApiResponse<JobApplicationDetailDto>
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy chi tiết đơn ứng tuyển {applicationId}");
                return new ApiResponse<JobApplicationDetailDto>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END GetApplicationDetailAsync ==========");
            }
        }
    }
    
}
