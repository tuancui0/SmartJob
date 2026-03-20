using api.DTOs.CV;
using api.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text.Json;

namespace api.Services.Frontend
{
    public class CvService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<CvService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public CvService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            ILogger<CvService> logger)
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
    if (httpContext == null)
    {
        _logger.LogWarning("HttpContext is null");
        return;
    }

    // Log tất cả cookies
    _logger.LogInformation("All cookies:");
    foreach (var cookie in httpContext.Request.Cookies)
    {
        _logger.LogInformation("  {Key}: {Value}", cookie.Key, cookie.Value);
    }

    // Thử lấy token từ cookie trước
    var token = httpContext.Request.Cookies["AccessToken"];
    
    // Nếu không có trong cookie, thử lấy từ User claims
    if (string.IsNullOrEmpty(token) && httpContext.User.Identity?.IsAuthenticated == true)
    {
        token = httpContext.User.FindFirst("AccessToken")?.Value;
        _logger.LogInformation("Token from claims: {HasToken}", !string.IsNullOrEmpty(token));
    }

    if (!string.IsNullOrEmpty(token))
    {
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        _logger.LogInformation("Added Authorization header with token: {Token}", 
            token.Substring(0, Math.Min(20, token.Length)) + "...");
    }
    else
    {
        _logger.LogWarning("No token found in cookies or claims!");
        
        // Log claims để debug
        if (httpContext.User.Identity?.IsAuthenticated == true)
        {
            _logger.LogInformation("User is authenticated but no token claim. Available claims:");
            foreach (var claim in httpContext.User.Claims)
            {
                _logger.LogInformation("  {Type}: {Value}", claim.Type, claim.Value);
            }
        }
    }
}

        public async Task<ApiResponse<CvUploadedResponse>> UploadCvAsync(IFormFile file, bool isDefault = false)
        {
            _logger.LogInformation("========== START UploadCvAsync ==========");

            try
            {
                AddAuthorizationHeader();

                using var content = new MultipartFormDataContent();
                var fileContent = new StreamContent(file.OpenReadStream());
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                content.Add(fileContent, "file", file.FileName);
                content.Add(new StringContent(isDefault.ToString()), "isDefault");

                var url = "/api/cv/upload";
                _logger.LogInformation("Calling API: POST {Url}", url);

                var response = await _httpClient.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Response Status: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Response Content: {Content}", responseContent); // Log FULL response

                if (!response.IsSuccessStatusCode)
                {
                    return new ApiResponse<CvUploadedResponse>
                    {
                        Success = false,
                        Message = $"HTTP Error: {response.StatusCode}"
                    };
                }

                // THỬ CÁC CÁCH PARSE

                // Cách 1: Parse trực tiếp CvUploadedResponse
                try
                {
                    var directData = JsonSerializer.Deserialize<CvUploadedResponse>(responseContent, _jsonOptions);
                    if (directData != null && directData.CvId > 0)
                    {
                        _logger.LogInformation("Direct parse successful");
                        return new ApiResponse<CvUploadedResponse>
                        {
                            Success = true,
                            Data = directData,
                            StatusCode = (int)response.StatusCode,
                            Message = "Success"
                        };
                    }
                }
                catch { }

                // Cách 2: Parse ApiResponse wrapper
                try
                {
                    var wrappedResponse = JsonSerializer.Deserialize<ApiResponse<CvUploadedResponse>>(responseContent, _jsonOptions);
                    if (wrappedResponse?.Success == true && wrappedResponse.Data != null)
                    {
                        _logger.LogInformation("Wrapped parse successful");
                        return wrappedResponse;
                    }
                }
                catch { }

                // Cách 3: Parse JsonElement để kiểm tra cấu trúc
                try
                {
                    using var jsonDoc = JsonDocument.Parse(responseContent);
                    var root = jsonDoc.RootElement;

                    _logger.LogInformation("Root element kind: {Kind}", root.ValueKind);

                    // Liệt kê tất cả properties
                    foreach (var prop in root.EnumerateObject())
                    {
                        _logger.LogInformation("Property: {Name} = {Value}", prop.Name, prop.Value.ToString());
                    }

                    // Nếu là object có property "data"
                    if (root.TryGetProperty("data", out var dataElement))
                    {
                        _logger.LogInformation("Found 'data' property of kind: {Kind}", dataElement.ValueKind);

                        var data = JsonSerializer.Deserialize<CvUploadedResponse>(dataElement.ToString(), _jsonOptions);
                        if (data != null)
                        {
                            var success = root.TryGetProperty("success", out var successEl) ? successEl.GetBoolean() : true;
                            var message = root.TryGetProperty("message", out var msgEl) ? msgEl.GetString() : "";
                            var statusCode = root.TryGetProperty("statusCode", out var codeEl) ? codeEl.GetInt32() : 200;

                            return new ApiResponse<CvUploadedResponse>
                            {
                                Success = success,
                                Message = message,
                                Data = data,
                                StatusCode = statusCode
                            };
                        }
                    }

                    // Nếu là CvUploadedResponse trực tiếp
                    var directCv = JsonSerializer.Deserialize<CvUploadedResponse>(responseContent, _jsonOptions);
                    if (directCv != null)
                    {
                        return new ApiResponse<CvUploadedResponse>
                        {
                            Success = true,
                            Data = directCv,
                            StatusCode = (int)response.StatusCode
                        };
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "JSON parse error");
                }

                return new ApiResponse<CvUploadedResponse>
                {
                    Success = false,
                    Message = "Không thể parse response từ server"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading CV");
                return new ApiResponse<CvUploadedResponse>
                {
                    Success = false,
                    Message = ex.Message
                };
            }
            finally
            {
                _logger.LogInformation("========== END UploadCvAsync ==========");
            }
        }
    }
}