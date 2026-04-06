using api.DTOs.Accounts;
using api.DTOs.Paging;
using api.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Net.Http;
using System.Net.Http.Headers;

namespace api.Services.Frontend
{
    public class AccountService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AccountService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public AccountService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<AccountService> logger)
        {
            _httpClient = httpClientFactory.CreateClient("ApiClient");
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            _logger.LogInformation("AccountService initialized with BaseAddress: {BaseAddress}", _httpClient.BaseAddress);
        }

        private void AddAuthorizationHeader()
        {
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["AccessToken"];
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
                _logger.LogDebug("Added Authorization header with token");
            }
        }

        private async Task<T?> DeserializeResponse<T>(HttpResponseMessage response) where T : class
        {
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("API returned error {StatusCode}: {Content}", response.StatusCode, content);
                return null;
            }

            try
            {
                var outerResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, _jsonOptions);

                if (outerResponse?.Success == true && outerResponse.Data != null)
                {
                    if (outerResponse.Data is JsonElement jsonElement)
                    {
                        if (jsonElement.TryGetProperty("data", out var innerDataElement))
                        {
                            var innerResult = JsonSerializer.Deserialize<T>(innerDataElement.ToString(), _jsonOptions);
                            return innerResult;
                        }

                        var directResult = JsonSerializer.Deserialize<T>(jsonElement.ToString(), _jsonOptions);
                        return directResult;
                    }

                    return outerResponse.Data as T;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing response: {Content}", content);
                return null;
            }
        }

        // SỬA: Trả về ApiResponse thay vì ApiResponse<T>
        private async Task<ApiResponse> HandleResponse(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();
            _logger.LogDebug("Response Content: {Content}", content);

            try
            {
                var apiResponse = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                return apiResponse ?? new ApiResponse { Success = false, Message = "Không thể parse response" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing response");
                return new ApiResponse { Success = false, Message = "Lỗi parse response" };
            }
        }

        // Thêm method mới để xử lý response có data
        private async Task<ApiResponse<T>> HandleResponseWithData<T>(HttpResponseMessage response) where T : class
        {
            var content = await response.Content.ReadAsStringAsync();
            _logger.LogDebug("Response Content: {Content}", content);

            try
            {
                var apiResponse = JsonSerializer.Deserialize<ApiResponse<T>>(content, _jsonOptions);
                return apiResponse ?? new ApiResponse<T> { Success = false, Message = "Không thể parse response" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing response");
                return new ApiResponse<T> { Success = false, Message = "Lỗi parse response" };
            }
        }

        #region Authentication

        public async Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request)
        {
            _logger.LogInformation("========== START AccountService.LoginAsync ==========");

            try
            {
                var url = "/api/account/login";
                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Raw Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Deserialize lớp 1
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        // Lấy data từ lớp 1 (chính là lớp 2)
                        var secondLayerJson = outerResponse.Data.ToString();
                        _logger.LogInformation("Second layer: {SecondLayer}", secondLayerJson);

                        // Deserialize lớp 2
                        var secondResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(secondLayerJson, _jsonOptions);

                        if (secondResponse?.Success == true && secondResponse.Data.ValueKind != JsonValueKind.Null)
                        {
                            // Lấy data thật (lớp 3)
                            var realDataJson = secondResponse.Data.ToString();
                            _logger.LogInformation("Real data: {RealData}", realDataJson);

                            // Deserialize data thật
                            var loginData = JsonSerializer.Deserialize<LoginResponseData>(realDataJson, _jsonOptions);

                            if (loginData != null)
                            {
                                _logger.LogInformation("Login successful for user: {Email}", loginData.User?.baseInfo?.Email);

                                // Tạo LoginResponse để trả về - QUAN TRỌNG: User phải được set đúng
                                var loginResponse = new LoginResponse
                                {
                                    AccessToken = loginData.AccessToken,
                                    RefreshToken = loginData.RefreshToken,
                                    User = new UserResponse  // Đảm bảo User không null
                                    {
                                        Id = loginData.User?.baseInfo?.Id ?? "",
                                        Email = loginData.User?.baseInfo?.Email ?? "",
                                        UserName = loginData.User?.baseInfo?.UserName ?? "",
                                        FullName = loginData.User?.baseInfo?.FullName ?? "",
                                        PhoneNumber = loginData.User?.baseInfo?.PhoneNumber ?? "",
                                        EmailConfirmed = loginData.User?.baseInfo?.EmailConfirmed ?? false,
                                        Roles = loginData.User?.baseInfo?.Roles ?? new List<string>(),
                                        PrimaryRole = loginData.User?.baseInfo?.PrimaryRole ?? "",
                                        CreatedAt = loginData.User?.baseInfo?.CreatedAt ?? DateTime.MinValue,
                                        UpdatedAt = loginData.User?.baseInfo?.UpdatedAt
                                    }
                                };

                                // Forward cookies
                                if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
                                {
                                    foreach (var cookie in cookies)
                                    {
                                        _httpContextAccessor.HttpContext?.Response.Headers.Append("Set-Cookie", cookie);
                                        _logger.LogInformation("Cookie forwarded: {Cookie}", cookie);
                                    }
                                }

                                _logger.LogInformation("Returning LoginResponse with User: {HasUser}", loginResponse.User != null);
                                return new ApiResponse<LoginResponse>
                                {
                                    Success = true,
                                    Data = loginResponse
                                };
                            }
                        }
                    }
                }

                return new ApiResponse<LoginResponse> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return new ApiResponse<LoginResponse> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END AccountService.LoginAsync ==========");
            }
        }

        public async Task<ApiResponse<LoginResponse>> RegisterCandidateAsync(RegisterCandidateRequest request)
        {
            _logger.LogInformation("========== START RegisterCandidateAsync ==========");

            try
            {
                var url = "/api/account/register/candidate";
                _logger.LogInformation("Calling API: POST {Url} with email: {Email}", url, request.Email);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<LoginResponse>>(content, _jsonOptions);

                    if (result?.Success == true && result.Data != null)
                    {
                        if (!string.IsNullOrEmpty(result.Data.AccessToken))
                        {
                            _httpContextAccessor.HttpContext?.Response.Cookies.Append("AccessToken", result.Data.AccessToken, new CookieOptions
                            {
                                HttpOnly = true,
                                Secure = true,
                                SameSite = SameSiteMode.Lax,
                                Expires = DateTime.UtcNow.AddDays(7)
                            });
                        }

                        if (!string.IsNullOrEmpty(result.Data.RefreshToken))
                        {
                            _httpContextAccessor.HttpContext?.Response.Cookies.Append("RefreshToken", result.Data.RefreshToken, new CookieOptions
                            {
                                HttpOnly = true,
                                Secure = true,
                                SameSite = SameSiteMode.Lax,
                                Expires = DateTime.UtcNow.AddDays(7)
                            });
                        }

                        _logger.LogInformation("Candidate registration successful for: {Email}", request.Email);
                    }

                    return result ?? new ApiResponse<LoginResponse> { Success = false, Message = "Registration failed" };
                }
                else
                {
                    var errorResponse = JsonSerializer.Deserialize<ApiResponse<LoginResponse>>(content, _jsonOptions);
                    return errorResponse ?? new ApiResponse<LoginResponse>
                    {
                        Success = false,
                        Message = $"HTTP Error: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RegisterCandidateAsync for email: {Email}", request.Email);
                return new ApiResponse<LoginResponse> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END RegisterCandidateAsync ==========");
            }
        }

        // Trong Services/Frontend/AccountService.cs
        public async Task<ApiResponse<LoginResponse>> RegisterEmployerAsync(RegisterEmployerRequest request)
        {
            _logger.LogInformation("========== START AccountService.RegisterEmployerAsync ==========");
            _logger.LogInformation("Registering employer with email: {Email}, company: {Company}",
                request.Email, request.CompanyName);

            try
            {
                var url = "/api/account/register/employer";
                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Raw Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    // Deserialize lớp 1
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        // Lấy data từ lớp 1 (lớp 2)
                        var secondLayerJson = outerResponse.Data.ToString();
                        _logger.LogInformation("Second layer: {SecondLayer}", secondLayerJson);

                        // Deserialize lớp 2
                        var secondResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(secondLayerJson, _jsonOptions);

                        if (secondResponse?.Success == true && secondResponse.Data.ValueKind != JsonValueKind.Null)
                        {
                            // Lấy data thật (lớp 3)
                            var realDataJson = secondResponse.Data.ToString();
                            _logger.LogInformation("Real data: {RealData}", realDataJson);

                            // Deserialize data thật
                            var realData = JsonSerializer.Deserialize<RegisterEmployerResponseData>(realDataJson, _jsonOptions);

                            if (realData != null)
                            {
                                _logger.LogInformation("Registration successful for email: {Email}", request.Email);

                                // Tạo LoginResponse để trả về
                                var loginResponse = new LoginResponse
                                {
                                    AccessToken = realData.AccessToken,
                                    RefreshToken = realData.RefreshToken,
                                    User = new UserResponse
                                    {
                                        Id = realData.User?.baseInfo?.Id ?? "",
                                        Email = realData.User?.baseInfo?.Email ?? "",
                                        UserName = realData.User?.baseInfo?.UserName ?? "",
                                        FullName = realData.User?.baseInfo?.FullName ?? "",
                                        PhoneNumber = realData.User?.baseInfo?.PhoneNumber ?? "",
                                        EmailConfirmed = realData.User?.baseInfo?.EmailConfirmed ?? false,
                                        Roles = realData.User?.baseInfo?.Roles ?? new List<string>(),
                                        PrimaryRole = realData.User?.baseInfo?.PrimaryRole ?? "",
                                        CreatedAt = realData.User?.baseInfo?.CreatedAt ?? DateTime.MinValue,
                                        UpdatedAt = realData.User?.baseInfo?.UpdatedAt
                                    }
                                };

                                // Forward cookies
                                if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
                                {
                                    foreach (var cookie in cookies)
                                    {
                                        _httpContextAccessor.HttpContext?.Response.Headers.Append("Set-Cookie", cookie);
                                        _logger.LogInformation("Cookie forwarded: {Cookie}", cookie);
                                    }
                                }

                                return new ApiResponse<LoginResponse>
                                {
                                    Success = true,
                                    Data = loginResponse
                                };
                            }
                        }
                    }
                }

                // Nếu có lỗi, trả về response lỗi
                var errorResponse = JsonSerializer.Deserialize<ApiResponse<LoginResponse>>(content, _jsonOptions);
                return errorResponse ?? new ApiResponse<LoginResponse> { Success = false, Message = "Đăng ký thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RegisterEmployerAsync for email: {Email}", request.Email);
                return new ApiResponse<LoginResponse> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END AccountService.RegisterEmployerAsync ==========");
            }
        }

        // Class để nhận dữ liệu từ API
        public class RegisterEmployerResponseData
        {
            public string AccessToken { get; set; } = string.Empty;
            public string RefreshToken { get; set; } = string.Empty;
            public RegisterEmployerUserData User { get; set; } = new();
        }

        public class RegisterEmployerUserData
        {
            public BaseInfo baseInfo { get; set; } = new();
            public EmployerProfile? profile { get; set; }
        }

        public class EmployerProfile
        {
            public int Id { get; set; }
            public string UserId { get; set; } = string.Empty;
            public string CompanyName { get; set; } = string.Empty;
            public string? CompanyLogo { get; set; }
            public string CompanyAddress { get; set; } = string.Empty;
            public string? Website { get; set; }
            public string? Description { get; set; }
            public string? TaxCode { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public int TotalJobs { get; set; }
            public int TotalApplications { get; set; }
        }

        // Services/Frontend/AccountService.cs
        // Services/Frontend/AccountService.cs
        public async Task<ApiResponse> LogoutAsync()
        {
            _logger.LogInformation("========== START AccountService.LogoutAsync ==========");

            try
            {
                // Thêm token vào header nếu có
                var token = _httpContextAccessor.HttpContext?.Request.Cookies["AccessToken"];
                if (!string.IsNullOrEmpty(token))
                {
                    _httpClient.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }

                var url = "/api/account/logout";
                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsync(url, null);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);

                // Kiểm tra nếu response là HTML (trang login)
                if (content.TrimStart().StartsWith("<"))
                {
                    _logger.LogWarning("API returned HTML (likely redirect to login). This is normal if already logged out.");
                    return new ApiResponse { Success = true, Message = "Đăng xuất thành công" };
                }

                // Thử parse JSON
                try
                {
                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    if (result != null)
                    {
                        _logger.LogInformation("Logout API successful");
                        return result;
                    }
                }
                catch (JsonException)
                {
                    _logger.LogWarning("Could not parse logout response as JSON");
                }

                return new ApiResponse { Success = true, Message = "Đăng xuất thành công" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling logout API");
                return new ApiResponse { Success = true, Message = "Đăng xuất thành công" };
            }
            finally
            {
                _logger.LogInformation("========== END AccountService.LogoutAsync ==========");
            }
        }
        #endregion

        #region Password Management

        public async Task<ApiResponse> ForgotPasswordAsync(string email)
        {
            _logger.LogInformation("========== START ForgotPasswordAsync ==========");

            try
            {
                var url = "/api/account/forgot-password";
                var request = new ForgotPasswordRequest { Email = email };

                _logger.LogInformation("Calling API: POST {Url} for email: {Email}", url, email);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                return await HandleResponse(response); // SỬA: dùng HandleResponse không generic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ForgotPasswordAsync for email: {Email}", email);
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END ForgotPasswordAsync ==========");
            }
        }

        public async Task<ApiResponse> ResetPasswordAsync(ResetPasswordRequest request)
        {
            _logger.LogInformation("========== START ResetPasswordAsync ==========");

            try
            {
                var url = "/api/account/reset-password";
                _logger.LogInformation("Calling API: POST {Url} for email: {Email}", url, request.Email);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogDebug("Response Content: {Content}", content);

                // Kiểm tra nếu response là HTML
                if (!string.IsNullOrEmpty(content) && content.TrimStart().StartsWith("<"))
                {
                    _logger.LogError("API returned HTML instead of JSON.");
                    return new ApiResponse { Success = false, Message = "Có lỗi xảy ra. Vui lòng thử lại sau." };
                }

                var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);

                if (result?.Success == true)
                {
                    return result;
                }

                return new ApiResponse { Success = false, Message = result?.Message ?? "Đặt lại mật khẩu thất bại" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ResetPasswordAsync");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END ResetPasswordAsync ==========");
            }
        }

        public async Task<ApiResponse> ChangePasswordAsync(ChangePasswordRequest request)
        {
            _logger.LogInformation("========== START ChangePasswordAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/account/change-password";
                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                return await HandleResponse(response); // SỬA: dùng HandleResponse không generic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ChangePasswordAsync");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END ChangePasswordAsync ==========");
            }
        }

        #endregion

        #region User Profile

        public async Task<ApiResponse<UserResponse>> GetCurrentUserAsync()
        {
            _logger.LogInformation("========== START GetCurrentUserAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/account/me";
                _logger.LogInformation("Calling API: GET {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        var userResponse = JsonSerializer.Deserialize<UserResponse>(outerResponse.Data.ToString(), _jsonOptions);
                        return new ApiResponse<UserResponse>
                        {
                            Success = true,
                            Data = userResponse
                        };
                    }
                }

                return new ApiResponse<UserResponse> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCurrentUserAsync");
                return new ApiResponse<UserResponse> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END GetCurrentUserAsync ==========");
            }
        }

        public async Task<ApiResponse<UserResponse>> UpdateProfileAsync(UpdateProfileRequest request)
        {
            _logger.LogInformation("========== START UpdateProfileAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/account/profile";
                _logger.LogInformation("Calling API: PUT {Url}", url);

                var response = await _httpClient.PutAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        if (outerResponse.Data.TryGetProperty("user", out var userElement))
                        {
                            var userResponse = JsonSerializer.Deserialize<UserResponse>(userElement.ToString(), _jsonOptions);
                            return new ApiResponse<UserResponse>
                            {
                                Success = true,
                                Data = userResponse,
                                Message = outerResponse.Message
                            };
                        }
                    }
                }

                return new ApiResponse<UserResponse> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateProfileAsync");
                return new ApiResponse<UserResponse> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END UpdateProfileAsync ==========");
            }
        }

        public async Task<ApiResponse> VerifyEmailAsync(string token)
        {
            _logger.LogInformation("========== START VerifyEmailAsync ==========");

            try
            {
                var url = "/api/account/verify-email";
                var request = new VerifyEmailRequest { Token = token };

                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                return await HandleResponse(response); // SỬA: dùng HandleResponse không generic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in VerifyEmailAsync");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END VerifyEmailAsync ==========");
            }
        }

        public async Task<ApiResponse> ResendVerificationEmailAsync()
        {
            _logger.LogInformation("========== START ResendVerificationEmailAsync ==========");

            try
            {
                AddAuthorizationHeader();
                var url = "/api/account/resend-verification-email";
                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsync(url, null);
                return await HandleResponse(response); // SỬA: dùng HandleResponse không generic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ResendVerificationEmailAsync");
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END ResendVerificationEmailAsync ==========");
            }
        }

        #endregion

        #region Admin APIs

        public async Task<ApiResponse<PagedResult<UserListItem>>> GetAllUsersAsync(UserQueryParams queryParams)
        {
            _logger.LogInformation("========== START GetAllUsersAsync ==========");

            try
            {
                AddAuthorizationHeader();

                var query = new Dictionary<string, string?>
                {
                    ["page"] = queryParams.Page.ToString(),
                    ["pageSize"] = queryParams.PageSize.ToString(),
                    ["role"] = queryParams.Role,
                    ["search"] = queryParams.Search,
                    ["sortBy"] = queryParams.SortBy,
                    ["sortDesc"] = queryParams.SortDesc.ToString(),
                    ["emailConfirmed"] = queryParams.EmailConfirmed?.ToString(),
                    ["createdFrom"] = queryParams.CreatedFrom?.ToString("yyyy-MM-dd"),
                    ["createdTo"] = queryParams.CreatedTo?.ToString("yyyy-MM-dd")
                };

                var queryString = string.Join("&", query
                    .Where(kv => !string.IsNullOrEmpty(kv.Value))
                    .Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value!)}"));

                var url = $"/api/account/users?{queryString}";
                _logger.LogInformation("Calling API: GET {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        var pagedResult = JsonSerializer.Deserialize<PagedResult<UserListItem>>(outerResponse.Data.ToString(), _jsonOptions);
                        return new ApiResponse<PagedResult<UserListItem>>
                        {
                            Success = true,
                            Data = pagedResult
                        };
                    }
                }

                return new ApiResponse<PagedResult<UserListItem>> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAllUsersAsync");
                return new ApiResponse<PagedResult<UserListItem>> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END GetAllUsersAsync ==========");
            }
        }

        public async Task<ApiResponse<UserDetail>> GetUserByIdAsync(string userId)
        {
            _logger.LogInformation("========== START GetUserByIdAsync for ID: {UserId} ==========", userId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/account/users/{userId}";
                _logger.LogInformation("Calling API: GET {Url}", url);

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Response: {Content}", content);

                if (response.IsSuccessStatusCode)
                {
                    var outerResponse = JsonSerializer.Deserialize<ApiResponse<JsonElement>>(content, _jsonOptions);

                    if (outerResponse?.Success == true && outerResponse.Data.ValueKind != JsonValueKind.Null)
                    {
                        var userDetail = JsonSerializer.Deserialize<UserDetail>(outerResponse.Data.ToString(), _jsonOptions);
                        return new ApiResponse<UserDetail>
                        {
                            Success = true,
                            Data = userDetail
                        };
                    }
                }

                return new ApiResponse<UserDetail> { Success = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetUserByIdAsync for ID: {UserId}", userId);
                return new ApiResponse<UserDetail> { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END GetUserByIdAsync ==========");
            }
        }

        public async Task<ApiResponse> UpdateUserRoleAsync(string userId, string role)
        {
            _logger.LogInformation("========== START UpdateUserRoleAsync for ID: {UserId}, Role: {Role} ==========", userId, role);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/account/users/{userId}/role";
                var request = new UpdateRoleRequest { Role = role };

                _logger.LogInformation("Calling API: PUT {Url}", url);

                var response = await _httpClient.PutAsJsonAsync(url, request);
                return await HandleResponse(response); // SỬA: dùng HandleResponse không generic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateUserRoleAsync for ID: {UserId}", userId);
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END UpdateUserRoleAsync ==========");
            }
        }

        public async Task<ApiResponse> DeleteUserAsync(string userId)
        {
            _logger.LogInformation("========== START DeleteUserAsync for ID: {UserId} ==========", userId);

            try
            {
                AddAuthorizationHeader();
                var url = $"/api/account/users/{userId}";
                _logger.LogInformation("Calling API: DELETE {Url}", url);

                var response = await _httpClient.DeleteAsync(url);
                return await HandleResponse(response); // SỬA: dùng HandleResponse không generic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteUserAsync for ID: {UserId}", userId);
                return new ApiResponse { Success = false, Message = ex.Message };
            }
            finally
            {
                _logger.LogInformation("========== END DeleteUserAsync ==========");
            }
        }

        #endregion

        #region Test

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/account/test");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }

    #region Response Models

    public class UserResponse
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
        public List<string> Roles { get; set; } = new();
        public string PrimaryRole { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class UserListItem
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
        public List<string> Roles { get; set; } = new();
        public string PrimaryRole { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool HasCandidateProfile { get; set; }
        public bool HasEmployerProfile { get; set; }
    }

    public class UserDetail : UserListItem
    {
        public CandidateProfileDto? CandidateProfile { get; set; }
        public EmployerDto? Employer { get; set; }
        public DateTime? LastLogin { get; set; }
    }

    // Services/Frontend/AccountService.cs - Thêm các class này ở cuối file

    public class LoginResponseData
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public UserData User { get; set; } = new();
    }

    public class UserData
    {
        public BaseInfo baseInfo { get; set; } = new();
        public object? profile { get; set; }
    }

    public class BaseInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
        public List<string> Roles { get; set; } = new();
        public string PrimaryRole { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    // Class để nhận response từ API
    public class ApiResponse<T>
    {
        public int StatusCode { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
        public List<string> Errors { get; set; } = new();
    }
    #endregion
}