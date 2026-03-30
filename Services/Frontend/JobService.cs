using api.DTOs.Job;
using api.DTOs.Paging;
using api.Helpers;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Net.Http;
using api.DTOs.Employer;
using api.DTOs.Job;

namespace api.Services.Frontend
{
    public class JobService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<JobService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public JobService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<JobService> logger)
        {
            _httpClient = httpClientFactory.CreateClient("ApiClient");
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            _logger.LogInformation("JobService initialized with BaseAddress: {BaseAddress}", _httpClient.BaseAddress);
        }

        private void AddAuthorizationHeader()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                _logger.LogWarning("HttpContext is null");
                return;
            }

            // Lấy token từ cookie
            var token = httpContext.Request.Cookies["AccessToken"];

            _logger.LogInformation("=== ADD AUTHORIZATION HEADER ===");
            _logger.LogInformation("Token from cookie: {HasToken}", !string.IsNullOrEmpty(token));

            if (!string.IsNullOrEmpty(token))
            {
                _logger.LogInformation("Token preview: {Token}", token.Substring(0, Math.Min(30, token.Length)) + "...");

                if (_httpClient.DefaultRequestHeaders.Contains("Authorization"))
                {
                    _httpClient.DefaultRequestHeaders.Remove("Authorization");
                }

                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                _logger.LogInformation("Authorization header added");

                // Verify header đã được thêm
                var authHeader = _httpClient.DefaultRequestHeaders.Authorization;
                _logger.LogInformation("Header value: {Scheme} {Parameter}",
                    authHeader?.Scheme,
                    authHeader?.Parameter?.Substring(0, Math.Min(20, authHeader?.Parameter?.Length ?? 0)) + "...");
            }
            else
            {
                _logger.LogWarning("NO TOKEN FOUND!");
            }
        }

        // Services/Frontend/JobService.cs
        public async Task<ApiResponse<PagedResult<JobListDto>>> GetPublicJobsAsync(
            string? keyword = null,
            string? location = null,
            decimal? salaryMin = null,
            decimal? salaryMax = null,
            string? jobType = null,
            string? experienceLevel = null,
            string? sort = "latest",
            int page = 1,
            int pageSize = 20,
            int? employerId = null)
        {
            AddAuthorizationHeader(); // SỬA: bỏ await
            _logger.LogInformation("========== START GetPublicJobsAsync ==========");

            try
            {
                var query = new Dictionary<string, string?>
                {
                    ["keyword"] = keyword,
                    ["location"] = location,
                    ["salaryMin"] = salaryMin?.ToString(),
                    ["salaryMax"] = salaryMax?.ToString(),
                    ["jobType"] = jobType,
                    ["experienceLevel"] = experienceLevel,
                    ["sort"] = sort,
                    ["page"] = page.ToString(),
                    ["pageSize"] = pageSize.ToString(),
                    ["employerId"] = employerId?.ToString()
                };

                var queryString = string.Join("&", query
                    .Where(kv => !string.IsNullOrEmpty(kv.Value))
                    .Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value!)}"));

                var url = $"/api/job?{queryString}";
                _logger.LogInformation("Calling API URL: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status Code: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Raw Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Deserialize response gốc từ API
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, _jsonOptions);

                    if (outerResponse?.Data == null)
                    {
                        _logger.LogWarning("Outer response data is null");
                        return new ApiResponse<PagedResult<JobListDto>>
                        {
                            Success = false,
                            Message = "Dữ liệu trả về không hợp lệ"
                        };
                    }

                    // Log để debug cấu trúc
                    _logger.LogInformation("Outer response type: {Type}", outerResponse.Data.GetType());

                    // TH1: Nếu outerResponse.Data là JsonElement
                    if (outerResponse.Data is JsonElement jsonElement)
                    {
                        _logger.LogInformation("Data is JsonElement, trying to get inner data");

                        // Kiểm tra xem có property "data" bên trong không
                        if (jsonElement.TryGetProperty("data", out var innerDataElement))
                        {
                            _logger.LogInformation("Found inner data property");
                            var innerResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobListDto>>>(
                                innerDataElement.ToString(), _jsonOptions);

                            if (innerResult?.Data != null)
                            {
                                var jobCount = innerResult.Data.Items?.Count ?? 0;
                                _logger.LogInformation("Successfully extracted inner data with {Count} jobs", jobCount);
                                return innerResult;
                            }
                        }

                        // TH2: Thử deserialize trực tiếp
                        var directResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobListDto>>>(
                            jsonElement.ToString(), _jsonOptions);

                        if (directResult?.Data != null)
                        {
                            _logger.LogInformation("Direct deserialization successful with {Count} jobs",
                                directResult.Data.Items?.Count ?? 0);
                            return directResult;
                        }
                    }
                    // TH3: Nếu outerResponse.Data đã là ApiResponse<PagedResult<JobListDto>>
                    else if (outerResponse.Data is ApiResponse<PagedResult<JobListDto>> innerApiResponse)
                    {
                        return innerApiResponse;
                    }

                    // TH4: Thử deserialize toàn bộ content
                    var fullResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobListDto>>>(content, _jsonOptions);
                    if (fullResult?.Data != null)
                    {
                        _logger.LogInformation("Full content deserialization successful with {Count} jobs",
                            fullResult.Data.Items?.Count ?? 0);
                        return fullResult;
                    }

                    _logger.LogWarning("Could not extract job data from response");
                    return new ApiResponse<PagedResult<JobListDto>>
                    {
                        Success = false,
                        Message = "Không thể trích xuất dữ liệu jobs từ response"
                    };
                }

                return new ApiResponse<PagedResult<JobListDto>>
                {
                    Success = false,
                    Message = $"Lỗi HTTP: {response.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPublicJobsAsync");
                return new ApiResponse<PagedResult<JobListDto>>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END GetPublicJobsAsync ==========");
            }
        }

        public async Task<ApiResponse<JobDetailDto>> GetJobDetailAsync(int id)
        {
            AddAuthorizationHeader(); // THÊM DÒNG NÀY
            _logger.LogInformation("========== START GetJobDetailAsync for Job ID: {JobId} ==========", id);

            try
            {
                var url = $"/api/job/{id}";
                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                _logger.LogInformation("Response Status Code: {StatusCode}", response.StatusCode);

                var content = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Xử lý response bị wrap 2 lớp
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, _jsonOptions);

                    if (outerResponse?.Data == null)
                    {
                        _logger.LogWarning("Outer response data is null");
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = false,
                            Message = "Dữ liệu trả về không hợp lệ"
                        };
                    }

                    // Nếu outerResponse.Data là JsonElement
                    if (outerResponse.Data is JsonElement jsonElement)
                    {
                        _logger.LogInformation("Data is JsonElement, trying to get inner data");

                        // Kiểm tra xem có property "data" bên trong không
                        if (jsonElement.TryGetProperty("data", out var innerDataElement))
                        {
                            _logger.LogInformation("Found inner data property");
                            var innerResult = JsonSerializer.Deserialize<ApiResponse<JobDetailDto>>(
                                innerDataElement.ToString(), _jsonOptions);

                            if (innerResult?.Data != null)
                            {
                                _logger.LogInformation("Successfully retrieved job: {Title}", innerResult.Data.Title);
                                return innerResult;
                            }
                        }

                        // Thử deserialize trực tiếp
                        var directResult = JsonSerializer.Deserialize<ApiResponse<JobDetailDto>>(
                            jsonElement.ToString(), _jsonOptions);

                        if (directResult?.Data != null)
                        {
                            _logger.LogInformation("Direct deserialization successful: {Title}", directResult.Data.Title);
                            return directResult;
                        }
                    }

                    // Thử deserialize toàn bộ content
                    var fullResult = JsonSerializer.Deserialize<ApiResponse<JobDetailDto>>(content, _jsonOptions);
                    if (fullResult?.Data != null)
                    {
                        _logger.LogInformation("Full content deserialization successful: {Title}", fullResult.Data.Title);
                        return fullResult;
                    }

                    _logger.LogWarning("Could not extract job data from response");
                    return new ApiResponse<JobDetailDto>
                    {
                        Success = false,
                        Message = "Không thể trích xuất dữ liệu job từ response"
                    };
                }
                else
                {
                    _logger.LogError("API returned error {StatusCode}: {Content}", response.StatusCode, content);

                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = false,
                            Message = "Không tìm thấy công việc"
                        };
                    }

                    return new ApiResponse<JobDetailDto>
                    {
                        Success = false,
                        Message = $"Lỗi từ server: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gọi API GetJobDetail cho job {id}");
                return new ApiResponse<JobDetailDto>
                {
                    Success = false,
                    Message = $"Có lỗi xảy ra: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END GetJobDetailAsync ==========");
            }
        }

        public async Task<ApiResponse<JobApplicationDto>> ApplyJobAsync(int jobId, int? cvId = null, string? coverLetter = null)
        {
            _logger.LogInformation("========== START ApplyJobAsync for Job ID: {JobId} ==========", jobId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/{jobId}/apply";
                var request = new { CvId = cvId, CoverLetter = coverLetter };

                _logger.LogInformation("Calling API: POST {Url} with CV ID: {CvId}", url, cvId);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse response 2 lớp
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Đường dẫn: data.data
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var result = JsonSerializer.Deserialize<JobApplicationDto>(secondData.ToString(), _jsonOptions);
                        return new ApiResponse<JobApplicationDto>
                        {
                            Success = true,
                            Data = result,
                            Message = "Ứng tuyển thành công"
                        };
                    }

                    // Fallback: parse trực tiếp
                    var directResult = JsonSerializer.Deserialize<ApiResponse<JobApplicationDto>>(content, _jsonOptions);
                    if (directResult?.Success == true)
                    {
                        return directResult;
                    }
                }

                return new ApiResponse<JobApplicationDto> { Success = false, Message = $"Lỗi: {response.StatusCode}" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error applying for job {jobId}");
                return new ApiResponse<JobApplicationDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<JobApplicationDto>>> GetMyApplicationsAsync(
     string? status = null, int page = 1, int pageSize = 20)
        {
            _logger.LogInformation("========== START GetMyApplicationsAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var query = $"?page={page}&pageSize={pageSize}" + (string.IsNullOrEmpty(status) ? "" : $"&status={status}");
                var url = $"/api/job/my-applications{query}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        // Parse items array
                        if (secondData.TryGetProperty("items", out var itemsElement))
                        {
                            var applications = new List<JobApplicationDto>();

                            foreach (var item in itemsElement.EnumerateArray())
                            {
                                var app = new JobApplicationDto
                                {
                                    Id = item.GetProperty("id").GetInt32(),
                                    JobId = item.GetProperty("jobId").GetInt32(),
                                    JobTitle = item.TryGetProperty("jobTitle", out var jt) ? jt.GetString() ?? "" : "",
                                    CompanyName = item.TryGetProperty("companyName", out var cn) ? cn.GetString() ?? "" : "",
                                    CompanyLogo = item.TryGetProperty("companyLogo", out var logo) ? logo.GetString() : "",  // ← THÊM DÒNG NÀY
                                    Status = item.GetProperty("status").GetString() ?? "Pending",
                                    AppliedDate = item.GetProperty("appliedDate").GetDateTime(),
                                    ReviewedDate = item.TryGetProperty("reviewedDate", out var rd) && rd.ValueKind != JsonValueKind.Null ? rd.GetDateTime() : null,
                                    Feedback = item.TryGetProperty("feedback", out var fb) ? fb.GetString() : ""
                                };
                                applications.Add(app);
                            }

                            var totalCount = secondData.TryGetProperty("totalCount", out var total) ? total.GetInt32() : 0;
                            var currentPage = secondData.TryGetProperty("page", out var p) ? p.GetInt32() : page;
                            var currentPageSize = secondData.TryGetProperty("pageSize", out var ps) ? ps.GetInt32() : pageSize;

                            var pagedResult = new PagedResult<JobApplicationDto>(
                                applications,
                                totalCount,
                                currentPage,
                                currentPageSize
                            );

                            return new ApiResponse<PagedResult<JobApplicationDto>>
                            {
                                Success = true,
                                Data = pagedResult,
                                Message = "Lấy danh sách đơn ứng tuyển thành công"
                            };
                        }
                    }
                }

                return new ApiResponse<PagedResult<JobApplicationDto>> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting applications");
                return new ApiResponse<PagedResult<JobApplicationDto>> { Success = false, Message = ex.Message };
            }
        }
        public async Task<ApiResponse<List<EmployerDto>>> GetTopEmployersAsync(int count = 6)
        {
            _logger.LogInformation("========== START GetTopEmployersAsync ==========");

            try
            {
                var url = $"/api/employer/top?count={count}";
                _logger.LogInformation("Calling API: GET {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        var employers = JsonSerializer.Deserialize<List<EmployerDto>>(outerResponse.Data.ToString(), _jsonOptions);
                        return new ApiResponse<List<EmployerDto>>
                        {
                            Success = true,
                            Data = employers ?? new List<EmployerDto>()
                        };
                    }
                }

                return new ApiResponse<List<EmployerDto>> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetTopEmployersAsync");
                return new ApiResponse<List<EmployerDto>> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END GetTopEmployersAsync ==========");
            }
        }

        public async Task<ApiResponse> SaveJobAsync(int jobId)
        {
            _logger.LogInformation("========== START SaveJobAsync for Job ID: {JobId} ==========", jobId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/{jobId}/save";

                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsync(url, null);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Save job successful for job {JobId}", jobId);
                    return result ?? new ApiResponse { Success = true };
                }
                else
                {
                    _logger.LogError("Save job failed: {StatusCode} - {Content}", response.StatusCode, content);

                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        return new ApiResponse
                        {
                            Success = false,
                            Message = "Vui lòng đăng nhập để lưu việc làm"
                        };
                    }

                    return result ?? new ApiResponse
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lưu job {jobId}");
                return new ApiResponse
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END SaveJobAsync ==========");
            }
        }

        public async Task<ApiResponse> UnsaveJobAsync(int jobId)
        {
            _logger.LogInformation("========== START UnsaveJobAsync for Job ID: {JobId} ==========", jobId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/{jobId}/save";

                _logger.LogInformation("Calling API: DELETE {Url}", url);

                var response = await _httpClient.DeleteAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse cấu trúc 3 lớp
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData))
                    {
                        if (firstData.TryGetProperty("data", out var secondData))
                        {
                            var success = secondData.TryGetProperty("success", out var s) && s.GetBoolean();
                            var message = secondData.TryGetProperty("message", out var m) ? m.GetString() : "";

                            if (success)
                            {
                                _logger.LogInformation("Unsave job successful for job {JobId}", jobId);
                                return new ApiResponse { Success = true, Message = message ?? "Đã bỏ lưu việc làm" };
                            }
                        }
                    }

                    // Fallback
                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    if (result?.Success == true)
                    {
                        return result;
                    }
                }

                _logger.LogError("Unsave job failed: {StatusCode}", response.StatusCode);
                return new ApiResponse
                {
                    Success = false,
                    Message = $"Lỗi: {response.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi bỏ lưu job {jobId}");
                return new ApiResponse
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END UnsaveJobAsync ==========");
            }
        }

        public async Task<ApiResponse<PagedResult<JobListDto>>> GetSavedJobsAsync(int page = 1, int pageSize = 20)
        {
            _logger.LogInformation("========== START GetSavedJobsAsync ==========");
            _logger.LogInformation("Parameters: page={Page}, pageSize={PageSize}", page, pageSize);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/saved?page={page}&pageSize={pageSize}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Raw Response Content: {Content}", content);  // ← Log raw response

                if (response.IsSuccessStatusCode)
                {
                    // Parse cấu trúc 3 lớp: data.data.data
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Lấy data lớp 1
                    if (root.TryGetProperty("data", out var firstData))
                    {
                        _logger.LogInformation("Found first data layer");

                        // Lấy data lớp 2
                        if (firstData.TryGetProperty("data", out var secondData))
                        {
                            _logger.LogInformation("Found second data layer");

                            // Lấy data lớp 3 (chứa items)
                            if (secondData.TryGetProperty("data", out var thirdData))
                            {
                                _logger.LogInformation("Found third data layer - parsing...");
                                var result = JsonSerializer.Deserialize<PagedResult<JobListDto>>(thirdData.ToString(), _jsonOptions);
                                if (result != null)
                                {
                                    _logger.LogInformation("Successfully parsed {Count} saved jobs", result.Items?.Count ?? 0);
                                    return new ApiResponse<PagedResult<JobListDto>>
                                    {
                                        Success = true,
                                        Data = result,
                                        Message = "Lấy danh sách việc làm đã lưu thành công"
                                    };
                                }
                            }
                            else
                            {
                                // Thử parse trực tiếp từ secondData
                                _logger.LogInformation("Trying to parse from second data layer");
                                var result = JsonSerializer.Deserialize<PagedResult<JobListDto>>(secondData.ToString(), _jsonOptions);
                                if (result != null)
                                {
                                    return new ApiResponse<PagedResult<JobListDto>>
                                    {
                                        Success = true,
                                        Data = result,
                                        Message = "Lấy danh sách việc làm đã lưu thành công"
                                    };
                                }
                            }
                        }
                    }

                    // Fallback: thử parse toàn bộ content
                    _logger.LogInformation("Fallback: trying to parse full content");
                    var fullResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobListDto>>>(content, _jsonOptions);
                    if (fullResult?.Success == true && fullResult.Data != null)
                    {
                        return fullResult;
                    }
                }

                _logger.LogError("Get saved jobs failed: {StatusCode}", response.StatusCode);
                return new ApiResponse<PagedResult<JobListDto>>
                {
                    Success = false,
                    Message = $"Lỗi: {response.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách job đã lưu");
                return new ApiResponse<PagedResult<JobListDto>>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END GetSavedJobsAsync ==========");
            }
        }

        public async Task<ApiResponse<bool>> IsJobSavedAsync(int jobId)
        {
            _logger.LogInformation("========== START IsJobSavedAsync for Job ID: {JobId} ==========", jobId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/{jobId}/is-saved";

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogDebug("Raw Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Đường dẫn: data.data
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        if (secondData.ValueKind == JsonValueKind.True || secondData.ValueKind == JsonValueKind.False)
                        {
                            var isSaved = secondData.GetBoolean();
                            _logger.LogInformation("Job {JobId} saved status: {IsSaved}", jobId, isSaved);
                            return new ApiResponse<bool>
                            {
                                Success = true,
                                Data = isSaved
                            };
                        }
                    }

                    // Fallback: data trực tiếp là boolean
                    if (root.TryGetProperty("data", out var data) &&
                        (data.ValueKind == JsonValueKind.True || data.ValueKind == JsonValueKind.False))
                    {
                        return new ApiResponse<bool>
                        {
                            Success = true,
                            Data = data.GetBoolean()
                        };
                    }
                }

                return new ApiResponse<bool> { Success = false, Data = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking saved status for job {jobId}");
                return new ApiResponse<bool> { Success = false, Data = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<JobRecommendationDto>>> GetRecommendedJobsAsync(int page = 1, int pageSize = 10)
        {
            _logger.LogInformation("========== START GetRecommendedJobsAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/recommended?page={page}&pageSize={pageSize}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobRecommendationDto>>>(content, _jsonOptions);
                    var count = result?.Data?.Items?.Count ?? 0;
                    _logger.LogInformation("Found {Count} recommended jobs", count);
                    return result ?? new ApiResponse<PagedResult<JobRecommendationDto>> { Success = false };
                }
                else
                {
                    _logger.LogError("Get recommended jobs failed: {StatusCode} - {Content}", response.StatusCode, content);
                    return new ApiResponse<PagedResult<JobRecommendationDto>>
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy job gợi ý");
                return new ApiResponse<PagedResult<JobRecommendationDto>>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END GetRecommendedJobsAsync ==========");
            }
        }

        // ──────────────────── EMPLOYER APIs ────────────────────

        public async Task<ApiResponse<PagedResult<JobEmployerDto>>> GetEmployerJobsAsync(
    string? status = null, int page = 1, int pageSize = 10)
        {
            _logger.LogInformation("========== START GetEmployerJobsAsync ==========");
            _logger.LogInformation("Parameters: status={Status}, page={Page}, pageSize={PageSize}", status, page, pageSize);

            try
            {
                AddAuthorizationHeader();
                var query = $"?page={page}&pageSize={pageSize}" + (string.IsNullOrEmpty(status) ? "" : $"&status={status}");
                var url = $"/api/job/employer/my-jobs{query}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Raw Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse lớp 1
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, _jsonOptions);

                    if (outerResponse?.Data == null)
                    {
                        _logger.LogWarning("Outer response data is null");
                        return new ApiResponse<PagedResult<JobEmployerDto>>
                        {
                            Success = false,
                            Message = "Dữ liệu trả về không hợp lệ"
                        };
                    }

                    // Nếu outerResponse.Data là JsonElement
                    if (outerResponse.Data is JsonElement jsonElement)
                    {
                        _logger.LogInformation("Data is JsonElement, trying to get inner data");

                        // Kiểm tra xem có property "data" bên trong không
                        if (jsonElement.TryGetProperty("data", out var innerDataElement))
                        {
                            _logger.LogInformation("Found inner data property");
                            // Parse lớp 2
                            var innerResponse = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobEmployerDto>>>(
                                innerDataElement.ToString(), _jsonOptions);

                            if (innerResponse?.Success == true && innerResponse.Data != null)
                            {
                                var count = innerResponse.Data.Items?.Count ?? 0;
                                _logger.LogInformation("Successfully extracted inner data with {Count} jobs", count);
                                return innerResponse;
                            }
                        }

                        // Thử deserialize trực tiếp từ lớp 2
                        var directResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobEmployerDto>>>(
                            jsonElement.ToString(), _jsonOptions);

                        if (directResult?.Success == true && directResult.Data != null)
                        {
                            _logger.LogInformation("Direct deserialization successful with {Count} jobs",
                                directResult.Data.Items?.Count ?? 0);
                            return directResult;
                        }
                    }

                    // Fallback: parse toàn bộ content
                    var fullResult = JsonSerializer.Deserialize<ApiResponse<PagedResult<JobEmployerDto>>>(content, _jsonOptions);
                    if (fullResult?.Success == true && fullResult.Data != null)
                    {
                        _logger.LogInformation("Full content deserialization successful");
                        return fullResult;
                    }

                    _logger.LogWarning("Could not extract job data from response");
                    return new ApiResponse<PagedResult<JobEmployerDto>>
                    {
                        Success = false,
                        Message = "Không thể trích xuất dữ liệu jobs từ response"
                    };
                }
                else
                {
                    _logger.LogError("Get employer jobs failed: {StatusCode} - {Content}", response.StatusCode, content);
                    return new ApiResponse<PagedResult<JobEmployerDto>>
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách job của employer");
                return new ApiResponse<PagedResult<JobEmployerDto>>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END GetEmployerJobsAsync ==========");
            }
        }

        public async Task<ApiResponse<JobDetailDto>> CreateJobAsync(JobCreateDto dto)
        {
            _logger.LogInformation("========== START CreateJobAsync ==========");
            _logger.LogInformation("Job title: {Title}, Location: {Location}, Type: {JobType}",
                dto.Title, dto.Location, dto.JobType);

            try
            {
                AddAuthorizationHeader();
                var url = "/api/job/employer";

                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsJsonAsync(url, dto);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<JobDetailDto>>(content, _jsonOptions);
                    _logger.LogInformation("Job created successfully with ID: {JobId}", result?.Data?.Id);
                    return result ?? new ApiResponse<JobDetailDto> { Success = false };
                }
                else
                {
                    _logger.LogError("Create job failed: {StatusCode} - {Content}", response.StatusCode, content);

                    // Xử lý lỗi 401 Unauthorized
                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = false,
                            Message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                            StatusCode = 401
                        };
                    }

                    // Xử lý lỗi 403 Forbidden
                    if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    {
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = false,
                            Message = "Bạn không có quyền thực hiện hành động này.",
                            StatusCode = 403
                        };
                    }

                    return new ApiResponse<JobDetailDto>
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo job mới");
                return new ApiResponse<JobDetailDto>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END CreateJobAsync ==========");
            }
        }
        public async Task<ApiResponse<JobDetailDto>> UpdateJobAsync(int id, JobUpdateDto dto)
        {
            _logger.LogInformation("========== START UpdateJobAsync for Job ID: {JobId} ==========", id);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/employer/{id}";

                _logger.LogInformation("Calling API: PUT {Url}", url);

                var response = await _httpClient.PutAsJsonAsync(url, dto);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse lớp 1
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, _jsonOptions);

                    if (outerResponse?.Data == null)
                    {
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = false,
                            Message = "Dữ liệu trả về không hợp lệ"
                        };
                    }

                    // Lấy data từ lớp 1 (là lớp 2)
                    if (outerResponse.Data is JsonElement jsonElement)
                    {
                        // Parse lớp 2
                        var innerResponse = JsonSerializer.Deserialize<ApiResponse<JobDetailDto>>(
                            jsonElement.ToString(), _jsonOptions);

                        if (innerResponse?.Success == true && innerResponse.Data != null)
                        {
                            _logger.LogInformation("Job updated successfully: {Title}", innerResponse.Data.Title);
                            return innerResponse;
                        }
                    }

                    // Fallback: parse trực tiếp
                    var directResult = JsonSerializer.Deserialize<ApiResponse<JobDetailDto>>(content, _jsonOptions);
                    if (directResult?.Success == true && directResult.Data != null)
                    {
                        return directResult;
                    }

                    return new ApiResponse<JobDetailDto>
                    {
                        Success = false,
                        Message = "Không thể parse response"
                    };
                }
                else
                {
                    _logger.LogError("Update job failed: {StatusCode} - {Content}", response.StatusCode, content);

                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = false,
                            Message = "Phiên đăng nhập đã hết hạn",
                            StatusCode = 401
                        };
                    }

                    return new ApiResponse<JobDetailDto>
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating job {id}");
                return new ApiResponse<JobDetailDto>
                {
                    Success = false,
                    Message = ex.Message
                };
            }
            finally
            {
                _logger.LogInformation("========== END UpdateJobAsync ==========");
            }
        }
        public async Task<ApiResponse> DeleteJobAsync(int id)
        {
            _logger.LogInformation("========== START DeleteJobAsync for Job ID: {JobId} ==========", id);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/employer/{id}";

                _logger.LogInformation("Calling API: DELETE {Url}", url);

                var response = await _httpClient.DeleteAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    _logger.LogInformation("Job deleted successfully");
                    return result ?? new ApiResponse { Success = true };
                }
                else
                {
                    _logger.LogError("Delete job failed: {StatusCode} - {Content}", response.StatusCode, content);
                    return new ApiResponse
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi xóa job {id}");
                return new ApiResponse
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END DeleteJobAsync ==========");
            }
        }

        public async Task<ApiResponse> ChangeJobStatusAsync(int id, string newStatus)
        {
            _logger.LogInformation("========== START ChangeJobStatusAsync for Job ID: {JobId} ==========", id);
            _logger.LogInformation("New status: {NewStatus}", newStatus);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/employer/{id}/status";
                var dto = new { NewStatus = newStatus };

                _logger.LogInformation("Calling API: PATCH {Url}", url);

                var response = await _httpClient.PatchAsJsonAsync(url, dto);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    _logger.LogInformation("Job status changed successfully");
                    return result ?? new ApiResponse { Success = true };
                }
                else
                {
                    _logger.LogError("Change job status failed: {StatusCode} - {Content}", response.StatusCode, content);
                    return new ApiResponse
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi đổi trạng thái job {id}");
                return new ApiResponse
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END ChangeJobStatusAsync ==========");
            }
        }

        public async Task<ApiResponse<PagedResult<JobApplicationDto>>> GetJobApplicantsAsync(
    int jobId, string? status = null, string? sort = "applied_date_desc", int page = 1, int pageSize = 20)
        {
            _logger.LogInformation("========== START GetJobApplicantsAsync for Job ID: {JobId} ==========", jobId);

            try
            {
                AddAuthorizationHeader();
                var query = $"?status={status}&sort={sort}&page={page}&pageSize={pageSize}";
                var url = $"/api/job/employer/{jobId}/applicants{query}";

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        if (secondData.TryGetProperty("items", out var itemsElement))
                        {
                            var applications = new List<JobApplicationDto>();

                            foreach (var item in itemsElement.EnumerateArray())
                            {
                                var app = new JobApplicationDto
                                {
                                    Id = item.GetProperty("id").GetInt32(),
                                    JobId = item.GetProperty("jobId").GetInt32(),
                                    JobTitle = item.TryGetProperty("jobTitle", out var jt) ? jt.GetString() ?? "" : "",
                                    CompanyName = item.TryGetProperty("companyName", out var cn) ? cn.GetString() ?? "" : "",

                                    // Thông tin ứng viên
                                    CandidateName = item.TryGetProperty("candidateName", out var candName)
                                        ? candName.GetString() ?? "Ứng viên"
                                        : item.TryGetProperty("candidateProfile", out var profile) && profile.TryGetProperty("fullName", out var fullName)
                                            ? fullName.GetString() ?? "Ứng viên"
                                            : "Ứng viên",

                                    CandidateEmail = item.TryGetProperty("candidateEmail", out var email)
                                        ? email.GetString() :
                                        item.TryGetProperty("candidateProfile", out var profile2) && profile2.TryGetProperty("email", out var email2)
                                            ? email2.GetString() : "",

                                    // ❌ ĐÃ BỎ CandidatePhone

                                    // Thông tin CV
                                    CVId = item.TryGetProperty("cvId", out var cvId) ? cvId.GetInt32() : (int?)null,
                                    CVFileName = item.TryGetProperty("cvFileName", out var cvFile) ? cvFile.GetString() : "",
                                    CVFileUrl = item.TryGetProperty("cvFileUrl", out var cvUrl) ? cvUrl.GetString() : "",
                                    CVFileSize = item.TryGetProperty("cvFileSize", out var cvSize) ? cvSize.GetInt64() : (long?)null,

                                    // Thông tin ứng tuyển
                                    CoverLetter = item.TryGetProperty("coverLetter", out var cl) ? cl.GetString() : "",
                                    Status = item.GetProperty("status").GetString() ?? "Pending",
                                    AppliedDate = item.GetProperty("appliedDate").GetDateTime(),
                                    ReviewedDate = item.TryGetProperty("reviewedDate", out var rd) && rd.ValueKind != JsonValueKind.Null
                                        ? rd.GetDateTime() : null,
                                    Feedback = item.TryGetProperty("feedback", out var fb) ? fb.GetString() : ""
                                };
                                applications.Add(app);
                            }

                            var totalCount = secondData.TryGetProperty("totalCount", out var total)
                                ? total.GetInt32() : 0;
                            var currentPage = secondData.TryGetProperty("page", out var p)
                                ? p.GetInt32() : page;
                            var currentPageSize = secondData.TryGetProperty("pageSize", out var ps)
                                ? ps.GetInt32() : pageSize;

                            var pagedResult = new PagedResult<JobApplicationDto>(
                                applications,
                                totalCount,
                                currentPage,
                                currentPageSize
                            );

                            return new ApiResponse<PagedResult<JobApplicationDto>>
                            {
                                Success = true,
                                Data = pagedResult,
                                Message = "Lấy danh sách ứng viên thành công"
                            };
                        }
                    }
                }

                return new ApiResponse<PagedResult<JobApplicationDto>>
                {
                    Success = false,
                    Data = new PagedResult<JobApplicationDto>(new List<JobApplicationDto>(), 0, page, pageSize),
                    Message = "Không có dữ liệu"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lấy danh sách ứng viên cho job {jobId}");
                return new ApiResponse<PagedResult<JobApplicationDto>>
                {
                    Success = false,
                    Message = ex.Message,
                    Data = new PagedResult<JobApplicationDto>(new List<JobApplicationDto>(), 0, page, pageSize)
                };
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

        public async Task<ApiResponse> UpdateApplicationStatusAsync(int applicationId, string newStatus, string? feedback = null)
        {
            _logger.LogInformation("========== START UpdateApplicationStatusAsync for Application ID: {ApplicationId} ==========", applicationId);
            _logger.LogInformation("New status: {NewStatus}, Feedback provided: {HasFeedback}", newStatus, feedback != null);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/employer/applications/{applicationId}/status";
                var dto = new { NewStatus = newStatus, Feedback = feedback };

                _logger.LogInformation("Calling API: PATCH {Url}", url);

                var response = await _httpClient.PatchAsJsonAsync(url, dto);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    _logger.LogInformation("Application status updated successfully");
                    return result ?? new ApiResponse { Success = true };
                }
                else
                {
                    _logger.LogError("Update application status failed: {StatusCode} - {Content}", response.StatusCode, content);
                    return new ApiResponse
                    {
                        Success = false,
                        Message = $"Lỗi: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi cập nhật trạng thái đơn ứng tuyển {applicationId}");
                return new ApiResponse
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}"
                };
            }
            finally
            {
                _logger.LogInformation("========== END UpdateApplicationStatusAsync ==========");
            }
        }
        public async Task<ApiResponse<bool>> HasAppliedAsync(int jobId)
        {
            _logger.LogInformation("========== START HasAppliedAsync for Job ID: {JobId} ==========", jobId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/job/{jobId}/has-applied";

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogDebug("Raw Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse JSON để lấy boolean từ data.data.hasApplied
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Đường dẫn: data.data.hasApplied
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData) &&
                        secondData.TryGetProperty("hasApplied", out var hasAppliedProp))
                    {
                        var hasApplied = hasAppliedProp.GetBoolean();
                        _logger.LogInformation("Job {JobId} applied status: {HasApplied}", jobId, hasApplied);

                        return new ApiResponse<bool>
                        {
                            Success = true,
                            Data = hasApplied
                        };
                    }

                    // Fallback: nếu response chỉ có 1 lớp
                    if (root.TryGetProperty("data", out var data) &&
                        data.TryGetProperty("hasApplied", out var prop))
                    {
                        return new ApiResponse<bool>
                        {
                            Success = true,
                            Data = prop.GetBoolean()
                        };
                    }
                }

                return new ApiResponse<bool> { Success = false, Data = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking applied status for job {jobId}");
                return new ApiResponse<bool> { Success = false, Data = false, Message = ex.Message };
            }
        }
        public async Task<ApiResponse<List<EmployerDto>>> GetAllEmployersAsync(string? search = null, int page = 1, int pageSize = 12)
        {
            _logger.LogInformation("========== START GetAllEmployersAsync ==========");
            _logger.LogInformation("Parameters: search={Search}, page={Page}, pageSize={PageSize}", search, page, pageSize);

            try
            {
                AddAuthorizationHeader();
                var query = $"?search={Uri.EscapeDataString(search ?? "")}&page={page}&pageSize={pageSize}";
                var url = $"/api/employer{query}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Raw Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse 3 lớp: root.data.data
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Lấy data lớp 1
                    if (root.TryGetProperty("data", out var firstData))
                    {
                        // Lấy data lớp 2
                        if (firstData.TryGetProperty("data", out var secondData))
                        {
                            // secondData là mảng employer
                            if (secondData.ValueKind == JsonValueKind.Array)
                            {
                                var employers = JsonSerializer.Deserialize<List<EmployerDto>>(secondData.ToString(), _jsonOptions);
                                _logger.LogInformation("Found {Count} employers", employers?.Count ?? 0);

                                return new ApiResponse<List<EmployerDto>>
                                {
                                    Success = true,
                                    Data = employers ?? new List<EmployerDto>()
                                };
                            }
                        }
                    }
                }

                return new ApiResponse<List<EmployerDto>> { Success = false, Data = new List<EmployerDto>() };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting employers list");
                return new ApiResponse<List<EmployerDto>> { Success = false, Message = ex.Message, Data = new List<EmployerDto>() };
            }
            finally
            {
                _logger.LogInformation("========== END GetAllEmployersAsync ==========");
            }
        }
        public async Task<ApiResponse<int>> GetTotalJobsCountAsync()
        {
            _logger.LogInformation("========== START GetTotalJobsCountAsync ==========");

            try
            {
                var url = "/api/job/total-count";
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        if (secondData.TryGetProperty("totalJobs", out var totalProp))
                        {
                            return new ApiResponse<int>
                            {
                                Success = true,
                                Data = totalProp.GetInt32()
                            };
                        }
                    }
                }

                return new ApiResponse<int> { Success = false, Data = 0 };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting total jobs count");
                return new ApiResponse<int> { Success = false, Data = 0, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<int>> GetTotalCandidatesCountAsync()
        {
            _logger.LogInformation("========== START GetTotalCandidatesCountAsync ==========");

            try
            {
                var url = "/api/candidate/total-count";
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        if (secondData.TryGetProperty("totalCandidates", out var totalProp))
                        {
                            return new ApiResponse<int>
                            {
                                Success = true,
                                Data = totalProp.GetInt32()
                            };
                        }
                    }
                }

                return new ApiResponse<int> { Success = false, Data = 0 };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting total candidates count");
                return new ApiResponse<int> { Success = false, Data = 0, Message = ex.Message };
            }
        }
        public async Task<ApiResponse<EmployerDto>> GetEmployerByIdAsync(int id)
        {
            _logger.LogInformation("========== START GetEmployerByIdAsync for ID: {EmployerId} ==========", id);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/employer/{id}";

                _logger.LogInformation("Calling API: {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Parse response 2 lớp
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Đường dẫn: data.data
                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var employer = JsonSerializer.Deserialize<EmployerDto>(secondData.ToString(), _jsonOptions);
                        return new ApiResponse<EmployerDto>
                        {
                            Success = true,
                            Data = employer
                        };
                    }

                    // Fallback: parse trực tiếp
                    var directResult = JsonSerializer.Deserialize<ApiResponse<EmployerDto>>(content, _jsonOptions);
                    if (directResult?.Success == true)
                    {
                        return directResult;
                    }
                }

                return new ApiResponse<EmployerDto> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting employer by id {id}");
                return new ApiResponse<EmployerDto> { Success = false, Message = ex.Message };
            }
        }
        public async Task<ApiResponse<EmployerDto>> GetCurrentEmployerInfoAsync()
        {
            _logger.LogInformation("========== START GetCurrentEmployerInfoAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/employer/current";

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Raw Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Cấu trúc: { data: { data: { ... } } } - 2 lớp data
                    if (root.TryGetProperty("data", out var firstData))
                    {
                        _logger.LogInformation("Found first data layer");

                        if (firstData.TryGetProperty("data", out var secondData))
                        {
                            _logger.LogInformation("Found second data layer - this should be the employer");

                            // secondData là employer object
                            var employer = JsonSerializer.Deserialize<EmployerDto>(secondData.ToString(), _jsonOptions);
                            if (employer != null)
                            {
                                _logger.LogInformation("Success! Employer ID: {Id}, Name: {Name}",
                                    employer.Id, employer.CompanyName);
                                return new ApiResponse<EmployerDto>
                                {
                                    Success = true,
                                    Data = employer,
                                    Message = "Lấy thông tin thành công"
                                };
                            }
                        }
                        else
                        {
                            // Nếu employer nằm trực tiếp trong firstData
                            _logger.LogInformation("Employer data at first layer");
                            var employer = JsonSerializer.Deserialize<EmployerDto>(firstData.ToString(), _jsonOptions);
                            if (employer != null)
                            {
                                return new ApiResponse<EmployerDto>
                                {
                                    Success = true,
                                    Data = employer,
                                    Message = "Lấy thông tin thành công"
                                };
                            }
                        }
                    }

                    // Fallback: thử parse toàn bộ
                    var fullResult = JsonSerializer.Deserialize<ApiResponse<EmployerDto>>(content, _jsonOptions);
                    if (fullResult?.Success == true && fullResult.Data != null)
                    {
                        return fullResult;
                    }
                }

                _logger.LogWarning("Could not parse employer info. Status: {StatusCode}", response.StatusCode);
                return new ApiResponse<EmployerDto>
                {
                    Success = false,
                    Message = $"Không thể lấy thông tin nhà tuyển dụng. Status: {response.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current employer info");
                return new ApiResponse<EmployerDto> { Success = false, Message = ex.Message };
            }
        }
        public async Task<ApiResponse<EmployerDto>> UpdateEmployerProfileAsync(UpdateEmployerDto dto)
        {
            _logger.LogInformation("========== START UpdateEmployerProfileAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/employer/current";

                _logger.LogInformation("Calling API: PUT {Url}", url);

                var response = await _httpClient.PutAsJsonAsync(url, dto);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    // Cấu trúc response: data.data
                    if (root.TryGetProperty("data", out var firstData))
                    {
                        if (firstData.TryGetProperty("data", out var secondData))
                        {
                            var employer = JsonSerializer.Deserialize<EmployerDto>(secondData.ToString(), _jsonOptions);
                            if (employer != null)
                            {
                                _logger.LogInformation("Successfully updated employer: Id={Id}, Name={Name}",
                                    employer.Id, employer.CompanyName);
                                return new ApiResponse<EmployerDto>
                                {
                                    Success = true,
                                    Data = employer,
                                    Message = "Cập nhật thông tin thành công"
                                };
                            }
                        }
                    }

                    // Fallback: parse trực tiếp
                    var directResult = JsonSerializer.Deserialize<ApiResponse<EmployerDto>>(content, _jsonOptions);
                    if (directResult?.Success == true && directResult.Data != null)
                    {
                        return directResult;
                    }
                }

                return new ApiResponse<EmployerDto>
                {
                    Success = false,
                    Message = $"Cập nhật thất bại. Status: {response.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating employer profile");
                return new ApiResponse<EmployerDto> { Success = false, Message = ex.Message };
            }
        }
    }
}