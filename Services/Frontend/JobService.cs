using api.DTOs.Job;
using api.DTOs.Paging;
using api.Helpers;
using System.Text.Json;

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

        private static JobListDto NormalizeJobList(JobListDto job)
        {
            job.CompanyLogo = MediaPathHelper.Normalize(job.CompanyLogo);
            return job;
        }

        private static JobDetailDto? NormalizeJobDetail(JobDetailDto? job)
        {
            if (job == null) return null;
            job.CompanyLogo = MediaPathHelper.Normalize(job.CompanyLogo);
            return job;
        }

        private static JobApplicationDto NormalizeApplication(JobApplicationDto application)
        {
            application.CompanyLogo = MediaPathHelper.Normalize(application.CompanyLogo) ?? string.Empty;
            return application;
        }

        // ==================== PUBLIC JOB APIs ====================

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

                var response = await _httpClient.GetAsync($"/api/job?{queryString}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var result = JsonSerializer.Deserialize<PagedResult<JobListDto>>(secondData.ToString(), _jsonOptions);
                        if (result?.Items != null)
                        {
                            result.Items = result.Items.Select(NormalizeJobList).ToList();
                        }
                        return new ApiResponse<PagedResult<JobListDto>>
                        {
                            Success = true,
                            Data = result,
                            Message = "Lấy danh sách việc làm thành công"
                        };
                    }
                }

                return new ApiResponse<PagedResult<JobListDto>> { Success = false, Message = "Không thể tải danh sách việc làm" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPublicJobsAsync");
                return new ApiResponse<PagedResult<JobListDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<JobDetailDto>> GetJobDetailAsync(int id)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/job/{id}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var result = NormalizeJobDetail(JsonSerializer.Deserialize<JobDetailDto>(secondData.ToString(), _jsonOptions));
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = true,
                            Data = result,
                            Message = "Lấy chi tiết việc làm thành công"
                        };
                    }
                }

                return new ApiResponse<JobDetailDto> { Success = false, Message = "Không tìm thấy việc làm" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in GetJobDetailAsync for job {id}");
                return new ApiResponse<JobDetailDto> { Success = false, Message = ex.Message };
            }
        }

        // ==================== CANDIDATE APIs ====================

        public async Task<ApiResponse<JobApplicationDto>> ApplyJobAsync(int jobId, int? cvId = null, string? coverLetter = null)
        {
            try
            {
                AddAuthorizationHeader();
                var request = new { CvId = cvId, CoverLetter = coverLetter };
                var response = await _httpClient.PostAsJsonAsync($"/api/job/{jobId}/apply", request);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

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
                }

                return new ApiResponse<JobApplicationDto> { Success = false, Message = "Ứng tuyển thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in ApplyJobAsync for job {jobId}");
                return new ApiResponse<JobApplicationDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<JobApplicationDto>>> GetMyApplicationsAsync(string? status = null, int page = 1, int pageSize = 20)
        {
            try
            {
                AddAuthorizationHeader();
                var query = $"?page={page}&pageSize={pageSize}" + (string.IsNullOrEmpty(status) ? "" : $"&status={status}");
                var response = await _httpClient.GetAsync($"/api/job/my-applications{query}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var result = JsonSerializer.Deserialize<PagedResult<JobApplicationDto>>(secondData.ToString(), _jsonOptions);
                        if (result?.Items != null)
                        {
                            result.Items = result.Items.Select(NormalizeApplication).ToList();
                        }
                        return new ApiResponse<PagedResult<JobApplicationDto>>
                        {
                            Success = true,
                            Data = result,
                            Message = "Lấy danh sách đơn ứng tuyển thành công"
                        };
                    }
                }

                return new ApiResponse<PagedResult<JobApplicationDto>> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetMyApplicationsAsync");
                return new ApiResponse<PagedResult<JobApplicationDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> SaveJobAsync(int jobId)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.PostAsync($"/api/job/{jobId}/save", null);
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);

                if (response.IsSuccessStatusCode)
                    return result ?? new ApiResponse { Success = true };

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return new ApiResponse { Success = false, Message = "Vui lòng đăng nhập để lưu việc làm" };

                return result ?? new ApiResponse { Success = false, Message = $"Lỗi: {response.StatusCode}" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lưu job {jobId}");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> UnsaveJobAsync(int jobId)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.DeleteAsync($"/api/job/{jobId}/save");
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
                        if (success) return new ApiResponse { Success = true, Message = message ?? "Đã bỏ lưu việc làm" };
                    }

                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    if (result?.Success == true) return result;
                }

                return new ApiResponse { Success = false, Message = $"Lỗi: {response.StatusCode}" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi bỏ lưu job {jobId}");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<JobListDto>>> GetSavedJobsAsync(int page = 1, int pageSize = 20)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync($"/api/job/saved?page={page}&pageSize={pageSize}");
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<PagedResult<JobListDto>>
                    {
                        Success = false,
                        Message = $"API trả về lỗi: {response.StatusCode}"
                    };
                }

                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                // Cấu trúc: data.data (2 lớp)
                var firstData = root.GetProperty("data");
                var secondData = firstData.GetProperty("data");

                var result = JsonSerializer.Deserialize<PagedResult<JobListDto>>(secondData.ToString(), _jsonOptions);
                if (result?.Items != null)
                {
                    result.Items = result.Items.Select(NormalizeJobList).ToList();
                }

                if (result != null)
                {
                    return new ApiResponse<PagedResult<JobListDto>>
                    {
                        Success = true,
                        Data = result,
                        Message = "Lấy danh sách việc làm đã lưu thành công"
                    };
                }

                return new ApiResponse<PagedResult<JobListDto>>
                {
                    Success = false,
                    Message = "Không thể parse dữ liệu từ server"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong GetSavedJobsAsync");
                return new ApiResponse<PagedResult<JobListDto>>
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }
        public async Task<ApiResponse<bool>> IsJobSavedAsync(int jobId)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync($"/api/job/{jobId}/is-saved");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        if (secondData.ValueKind == JsonValueKind.True || secondData.ValueKind == JsonValueKind.False)
                            return new ApiResponse<bool> { Success = true, Data = secondData.GetBoolean() };
                    }

                    if (root.TryGetProperty("data", out var data) &&
                        (data.ValueKind == JsonValueKind.True || data.ValueKind == JsonValueKind.False))
                        return new ApiResponse<bool> { Success = true, Data = data.GetBoolean() };
                }

                return new ApiResponse<bool> { Success = false, Data = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking saved status for job {jobId}");
                return new ApiResponse<bool> { Success = false, Data = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<bool>> HasAppliedAsync(int jobId)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.GetAsync($"/api/job/{jobId}/has-applied");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData) &&
                        secondData.TryGetProperty("hasApplied", out var hasAppliedProp))
                    {
                        return new ApiResponse<bool> { Success = true, Data = hasAppliedProp.GetBoolean() };
                    }
                }

                return new ApiResponse<bool> { Success = false, Data = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in HasAppliedAsync for job {jobId}");
                return new ApiResponse<bool> { Success = false, Data = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<int>> GetTotalJobsCountAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/job/total-count");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData) &&
                        secondData.TryGetProperty("totalJobs", out var totalProp))
                    {
                        return new ApiResponse<int> { Success = true, Data = totalProp.GetInt32() };
                    }
                }

                return new ApiResponse<int> { Success = false, Data = 0 };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetTotalJobsCountAsync");
                return new ApiResponse<int> { Success = false, Data = 0, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<int>> GetTotalCandidatesCountAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/candidate/total-count");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData) &&
                        secondData.TryGetProperty("totalCandidates", out var totalProp))
                    {
                        return new ApiResponse<int> { Success = true, Data = totalProp.GetInt32() };
                    }
                }

                return new ApiResponse<int> { Success = false, Data = 0 };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetTotalCandidatesCountAsync");
                return new ApiResponse<int> { Success = false, Data = 0, Message = ex.Message };
            }
        }

        // ==================== EMPLOYER JOB MANAGEMENT APIs ====================

        public async Task<ApiResponse<PagedResult<JobEmployerDto>>> GetEmployerJobsAsync(string? status = null, int page = 1, int pageSize = 10)
        {
            try
            {
                AddAuthorizationHeader();
                var query = $"?page={page}&pageSize={pageSize}" + (string.IsNullOrEmpty(status) ? "" : $"&status={status}");
                var response = await _httpClient.GetAsync($"/api/job/employer/my-jobs{query}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var result = JsonSerializer.Deserialize<PagedResult<JobEmployerDto>>(secondData.ToString(), _jsonOptions);
                        return new ApiResponse<PagedResult<JobEmployerDto>>
                        {
                            Success = true,
                            Data = result,
                            Message = "Lấy danh sách tin tuyển dụng thành công"
                        };
                    }
                }

                return new ApiResponse<PagedResult<JobEmployerDto>> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetEmployerJobsAsync");
                return new ApiResponse<PagedResult<JobEmployerDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<JobDetailDto>> CreateJobAsync(JobCreateDto dto)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.PostAsJsonAsync("/api/job/employer", dto);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("data", out var firstData) &&
                        firstData.TryGetProperty("data", out var secondData))
                    {
                        var result = JsonSerializer.Deserialize<JobDetailDto>(secondData.ToString(), _jsonOptions);
                        return new ApiResponse<JobDetailDto>
                        {
                            Success = true,
                            Data = result,
                            Message = "Đăng tin thành công"
                        };
                    }
                }

                return new ApiResponse<JobDetailDto> { Success = false, Message = "Đăng tin thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateJobAsync");
                return new ApiResponse<JobDetailDto> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<JobDetailDto>> UpdateJobAsync(int id, JobUpdateDto dto)
{
    try
    {
        AddAuthorizationHeader();
        var response = await _httpClient.PutAsJsonAsync($"/api/job/employer/{id}", dto);
        var content = await response.Content.ReadAsStringAsync();
        
        _logger.LogInformation("UpdateJobAsync response: {Content}", content);

        if (response.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            // Cấu trúc: data.data (2 lớp)
            if (root.TryGetProperty("data", out var firstData) &&
                firstData.TryGetProperty("data", out var secondData))
            {
                var result = JsonSerializer.Deserialize<JobDetailDto>(secondData.ToString(), _jsonOptions);
                return new ApiResponse<JobDetailDto>
                {
                    Success = true,
                    Data = result,
                    Message = "Cập nhật tin thành công"
                };
            }
            
            // Fallback: nếu chỉ có 1 lớp data
            if (root.TryGetProperty("data", out var singleData))
            {
                var result = JsonSerializer.Deserialize<JobDetailDto>(singleData.ToString(), _jsonOptions);
                return new ApiResponse<JobDetailDto>
                {
                    Success = true,
                    Data = result,
                    Message = "Cập nhật tin thành công"
                };
            }
        }

        return new ApiResponse<JobDetailDto> { Success = false, Message = "Cập nhật thất bại" };
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, $"Error in UpdateJobAsync for job {id}");
        return new ApiResponse<JobDetailDto> { Success = false, Message = ex.Message };
    }
}
        public async Task<ApiResponse> DeleteJobAsync(int id)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.DeleteAsync($"/api/job/employer/{id}");
                return response.IsSuccessStatusCode
                    ? new ApiResponse { Success = true, Message = "Xóa tin thành công" }
                    : new ApiResponse { Success = false, Message = "Xóa thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in DeleteJobAsync for job {id}");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse> ChangeJobStatusAsync(int id, string newStatus)
        {
            try
            {
                AddAuthorizationHeader();
                var response = await _httpClient.PatchAsJsonAsync($"/api/job/employer/{id}/status", new { NewStatus = newStatus });
                return response.IsSuccessStatusCode
                    ? new ApiResponse { Success = true, Message = "Đã cập nhật trạng thái" }
                    : new ApiResponse { Success = false, Message = "Cập nhật thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in ChangeJobStatusAsync for job {id}");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ApiResponse<PagedResult<JobApplicationDto>>> GetJobApplicantsAsync(
    int jobId, string? status = null, string? sort = "applied_date_desc", int page = 1, int pageSize = 20)
        {
            try
            {
                AddAuthorizationHeader();
                var query = $"?status={status}&sort={sort}&page={page}&pageSize={pageSize}";
                var response = await _httpClient.GetAsync($"/api/job/employer/{jobId}/applicants{query}");
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<PagedResult<JobApplicationDto>>
                    {
                        Success = false,
                        Data = new PagedResult<JobApplicationDto>(new List<JobApplicationDto>(), 0, page, pageSize),
                        Message = "Không có dữ liệu"
                    };
                }

                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                if (!root.TryGetProperty("data", out var firstData) ||
                    !firstData.TryGetProperty("data", out var secondData))
                {
                    return new ApiResponse<PagedResult<JobApplicationDto>> { Success = false };
                }

                if (!secondData.TryGetProperty("items", out var itemsElement))
                {
                    return new ApiResponse<PagedResult<JobApplicationDto>> { Success = false };
                }

                var applications = new List<JobApplicationDto>();

                foreach (var item in itemsElement.EnumerateArray())
                {
                    var app = new JobApplicationDto
                    {
                        Id = item.GetProperty("id").GetInt32(),
                        JobId = item.GetProperty("jobId").GetInt32(),
                        JobTitle = item.TryGetProperty("jobTitle", out var jt) ? jt.GetString() ?? "" : "",
                        CompanyName = item.TryGetProperty("companyName", out var cn) ? cn.GetString() ?? "" : "",
                        CandidateName = item.TryGetProperty("candidateName", out var candName)
                            ? candName.GetString() ?? "Ứng viên"
                            : item.TryGetProperty("candidateProfile", out var profile) && profile.TryGetProperty("fullName", out var fullName)
                                ? fullName.GetString() ?? "Ứng viên"
                                : "Ứng viên",
                        CandidateEmail = item.TryGetProperty("candidateEmail", out var email)
                            ? email.GetString()
                            : item.TryGetProperty("candidateProfile", out var profile2) && profile2.TryGetProperty("email", out var email2)
                                ? email2.GetString() : "",
                        CVId = item.TryGetProperty("cvId", out var cvId) ? cvId.GetInt32() : (int?)null,
                        CVFileName = item.TryGetProperty("cvFileName", out var cvFile) ? cvFile.GetString() : "",
                        CVFileUrl = item.TryGetProperty("cvFileUrl", out var cvUrl) ? cvUrl.GetString() : "",
                        CVFileSize = item.TryGetProperty("cvFileSize", out var cvSize) ? cvSize.GetInt64() : (long?)null,
                        CoverLetter = item.TryGetProperty("coverLetter", out var cl) ? cl.GetString() : "",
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

                return new ApiResponse<PagedResult<JobApplicationDto>>
                {
                    Success = true,
                    Data = new PagedResult<JobApplicationDto>(applications, totalCount, currentPage, currentPageSize),
                    Message = "Lấy danh sách ứng viên thành công"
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

        public async Task<ApiResponse> UpdateApplicationStatusAsync(int applicationId, string newStatus, string? feedback = null)
{
    try
    {
        AddAuthorizationHeader();
        var response = await _httpClient.PatchAsJsonAsync($"/api/job/employer/applications/{applicationId}/status", 
            new { NewStatus = newStatus, Feedback = feedback });
        
        var content = await response.Content.ReadAsStringAsync();
        _logger.LogInformation("Update status response: {Content}", content);
        
        if (response.IsSuccessStatusCode)
        {
            return new ApiResponse { Success = true, Message = "Cập nhật trạng thái thành công" };
        }
        
        return new ApiResponse { Success = false, Message = $"Lỗi: {response.StatusCode}" };
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, $"Error in UpdateApplicationStatusAsync for application {applicationId}");
        return new ApiResponse { Success = false, Message = ex.Message };
    }
}
    }
}
