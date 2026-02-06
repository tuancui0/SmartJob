using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
namespace api.Helpers.MiddleWare
{
    public class GlobalException
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalException> _logger;

        public GlobalException(RequestDelegate next, ILogger<GlobalException> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            var (statusCode, message) = exception switch
            {
                // 1. Lỗi nghiệp vụ (tự ném)
                ErrorException err => (err.StatusCode, err.Message),

                // 2. Lỗi cấu hình JWT
                InvalidOperationException ioe when ioe.Message.Contains("JWT", StringComparison.OrdinalIgnoreCase)
                    => (StatusCodes.Status500InternalServerError, "Lỗi cấu hình JWT. Vui lòng kiểm tra appsettings.json."),

                // 3. Token lỗi
                SecurityTokenExpiredException => (StatusCodes.Status401Unauthorized, "Token đã hết hạn."),
                SecurityTokenInvalidSignatureException => (StatusCodes.Status401Unauthorized, "Chữ ký token không hợp lệ."),
                SecurityTokenInvalidAudienceException => (StatusCodes.Status401Unauthorized, "Audience không hợp lệ."),
                SecurityTokenInvalidIssuerException => (StatusCodes.Status401Unauthorized, "Issuer không hợp lệ."),
                SecurityTokenException => (StatusCodes.Status401Unauthorized, "Token không hợp lệ."),

                // 4. Lỗi xác thực
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Yêu cầu xác thực."),

                // 5. Lỗi hệ thống (không lộ chi tiết)
                _ => (StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.")
            };

            // Ghi log
            if (statusCode >= 500)
                _logger.LogError(exception, "Server error: {Message}", exception.Message);
            else if (statusCode == 401)
                _logger.LogWarning(exception, "Authentication error: {Message}", exception.Message);
            else
                _logger.LogInformation(exception, "Handled exception: {Message}", exception.Message);

            // Trả về response
            var response = new ApiResponse
            {
                StatusCode = statusCode,
                Message = message,
                Data = null
            };

            context.Response.StatusCode = statusCode;

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(json);
        }
    }
}