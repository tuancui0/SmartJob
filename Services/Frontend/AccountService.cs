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
            _logger.LogInformation("========== START AccountService.RegisterCandidateAsync ==========");
            _logger.LogInformation("Registering candidate with email: {Email}", request.Email);

            try
            {
                var url = "/api/account/register/candidate";

                _logger.LogInformation("Calling API: POST {Url}", url);
                _logger.LogInformation("BaseAddress: {BaseAddress}", _httpClient.BaseAddress);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status Code: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Response Content: {Content}", content);

                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<LoginResponse>
                    {
                        Success = false,
                        Message = $"API returned error: {response.StatusCode}"
                    };
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                // Parse lớp 1
                var outerDoc = JsonDocument.Parse(content);
                var outerRoot = outerDoc.RootElement;

                var result = new ApiResponse<LoginResponse>
                {
                    StatusCode = outerRoot.GetProperty("statusCode").GetInt32(),
                    Success = outerRoot.GetProperty("success").GetBoolean(),
                    Message = outerRoot.GetProperty("message").GetString() ?? "",
                    Errors = new List<string>()
                };

                // Lấy data từ lớp 1 (chính là lớp 2)
                if (outerRoot.TryGetProperty("data", out var middleData) && middleData.ValueKind != JsonValueKind.Null)
                {
                    // Lấy data từ lớp 2 (chính là dữ liệu thật)
                    if (middleData.TryGetProperty("data", out var realData) && realData.ValueKind != JsonValueKind.Null)
                    {
                        // Deserialize dữ liệu thật vào LoginResponse
                        var loginData = JsonSerializer.Deserialize<LoginResponseData>(realData.GetRawText(), options);

                        if (loginData != null)
                        {
                            result.Data = new LoginResponse
                            {
                                AccessToken = loginData.AccessToken,
                                RefreshToken = loginData.RefreshToken,
                                User = new UserResponse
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

                            _logger.LogInformation("Successfully parsed login data for user: {Email}", loginData.User?.baseInfo?.Email);
                        }
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RegisterCandidateAsync");
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    Message = $"Error: {ex.Message}"
                };
            }
        }

        // Class để nhận dữ liệu từ API (thêm vào cuối file)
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

        // Trong Services/Frontend/AccountService.cs
        public async Task<ApiResponse<LoginResponse>> RegisterEmployerAsync(RegisterEmployerRequest request)
        {
            _logger.LogInformation("========== START AccountService.RegisterEmployerAsync ==========");
            _logger.LogInformation("Registering employer with email: {Email}, company: {Company}",
                request.Email, request.CompanyName);

            try
            {
                var url = "/api/account/register/employer";

                _logger.LogInformation("Calling API: POST {Url}", url);
                _logger.LogInformation("BaseAddress: {BaseAddress}", _httpClient.BaseAddress);

                var response = await _httpClient.PostAsJsonAsync(url, request);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status Code: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Response Content: {Content}", content);

                // Xử lý BadRequest - lấy chi tiết lỗi từ API
                if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    try
                    {
                        using var errorDoc = JsonDocument.Parse(content);
                        var errorRoot = errorDoc.RootElement;

                        string errorMessage = "Dữ liệu không hợp lệ";

                        if (errorRoot.TryGetProperty("message", out var msgProp))
                        {
                            errorMessage = msgProp.GetString() ?? errorMessage;
                        }

                        // Lấy chi tiết errors
                        if (errorRoot.TryGetProperty("errors", out var errorsProp))
                        {
                            if (errorsProp.ValueKind == JsonValueKind.Object)
                            {
                                foreach (var prop in errorsProp.EnumerateObject())
                                {
                                    var errorValues = prop.Value.EnumerateArray().Select(x => x.GetString());
                                    errorMessage += $"\n- {prop.Name}: {string.Join(", ", errorValues)}";
                                }
                            }
                            else if (errorsProp.ValueKind == JsonValueKind.Array)
                            {
                                var errors = errorsProp.EnumerateArray().Select(x => x.GetString());
                                errorMessage += $"\n- {string.Join("\n- ", errors)}";
                            }
                            else if (errorsProp.ValueKind == JsonValueKind.String)
                            {
                                errorMessage += $"\n- {errorsProp.GetString()}";
                            }
                        }

                        return new ApiResponse<LoginResponse>
                        {
                            Success = false,
                            Message = errorMessage,
                            StatusCode = (int)response.StatusCode
                        };
                    }
                    catch (JsonException)
                    {
                        return new ApiResponse<LoginResponse>
                        {
                            Success = false,
                            Message = $"Bad Request: {content}",
                            StatusCode = (int)response.StatusCode
                        };
                    }
                }

                // Xử lý lỗi khác (Unauthorized, NotFound, etc.)
                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<LoginResponse>
                    {
                        Success = false,
                        Message = $"API returned error: {response.StatusCode}",
                        StatusCode = (int)response.StatusCode
                    };
                }

                // ========== PARSE JSON THÀNH CÔNG ==========
                // Cấu trúc JSON trả về:
                // {
                //   "statusCode": 200,
                //   "success": true,
                //   "message": "Success",
                //   "data": {
                //     "statusCode": 200,
                //     "success": true,
                //     "message": "Success",
                //     "data": {
                //       "accessToken": "...",
                //       "refreshToken": "...",
                //       "user": { ... }
                //     },
                //     "errors": []
                //   },
                //   "errors": []
                // }

                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                // Lấy thông tin từ lớp JSON thứ nhất
                var statusCode = root.GetProperty("statusCode").GetInt32();
                var success = root.GetProperty("success").GetBoolean();
                var message = root.GetProperty("message").GetString() ?? "";

                if (!success)
                {
                    return new ApiResponse<LoginResponse>
                    {
                        Success = false,
                        Message = message,
                        StatusCode = statusCode
                    };
                }

                // Lấy data từ lớp thứ nhất (chứa lớp thứ hai)
                var firstData = root.GetProperty("data");

                // Lấy data từ lớp thứ hai (chứa dữ liệu thật)
                var secondData = firstData.GetProperty("data");

                // Lấy AccessToken và RefreshToken
                var accessToken = secondData.GetProperty("accessToken").GetString() ?? "";
                var refreshToken = secondData.GetProperty("refreshToken").GetString() ?? "";

                // Lấy thông tin User
                var userElement = secondData.GetProperty("user");
                var baseInfoElement = userElement.GetProperty("baseInfo");

                // Tạo UserResponse
                var user = new UserResponse
                {
                    Id = baseInfoElement.GetProperty("id").GetString() ?? "",
                    Email = baseInfoElement.GetProperty("email").GetString() ?? "",
                    UserName = baseInfoElement.GetProperty("userName").GetString() ?? "",
                    FullName = baseInfoElement.GetProperty("fullName").GetString() ?? "",
                    PhoneNumber = baseInfoElement.GetProperty("phoneNumber").GetString() ?? "",
                    EmailConfirmed = baseInfoElement.GetProperty("emailConfirmed").GetBoolean(),
                    PrimaryRole = baseInfoElement.GetProperty("primaryRole").GetString() ?? "",
                    CreatedAt = baseInfoElement.GetProperty("createdAt").GetDateTime(),
                    UpdatedAt = baseInfoElement.TryGetProperty("updatedAt", out var updatedAtProp) && updatedAtProp.ValueKind != JsonValueKind.Null
                        ? updatedAtProp.GetDateTime()
                        : null,
                    Roles = new List<string>()
                };

                // Lấy danh sách Roles
                if (baseInfoElement.TryGetProperty("roles", out var rolesArray) && rolesArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var role in rolesArray.EnumerateArray())
                    {
                        var roleValue = role.GetString();
                        if (!string.IsNullOrEmpty(roleValue))
                        {
                            user.Roles.Add(roleValue);
                        }
                    }
                }

                // (Tùy chọn) Lấy thông tin Profile của Employer
                if (userElement.TryGetProperty("profile", out var profileElement) && profileElement.ValueKind != JsonValueKind.Null)
                {
                    // Có thể parse thêm thông tin profile nếu cần
                    _logger.LogInformation("Employer profile found for user: {UserId}", user.Id);
                }

                // Tạo LoginResponse để trả về
                var loginResponse = new LoginResponse
                {
                    AccessToken = accessToken,
                    RefreshToken = refreshToken,
                    User = user
                };

                _logger.LogInformation("Successfully registered employer: {Email}, UserId: {UserId}",
                    request.Email, user.Id);

                return new ApiResponse<LoginResponse>
                {
                    Success = true,
                    Data = loginResponse,
                    Message = "Đăng ký nhà tuyển dụng thành công",
                    StatusCode = statusCode,
                    Errors = new List<string>()
                };
            }
            catch (HttpRequestException httpEx)
            {
                _logger.LogError(httpEx, "HTTP request failed for RegisterEmployerAsync");
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    Message = $"Không thể kết nối đến server: {httpEx.Message}",
                    StatusCode = 500
                };
            }
            catch (JsonException jsonEx)
            {
                _logger.LogError(jsonEx, "JSON parse error in RegisterEmployerAsync");
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    Message = $"Lỗi parse dữ liệu từ server: {jsonEx.Message}",
                    StatusCode = 500
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RegisterEmployerAsync for email: {Email}", request.Email);
                return new ApiResponse<LoginResponse>
                {
                    Success = false,
                    Message = $"Lỗi: {ex.Message}",
                    StatusCode = 500
                };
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