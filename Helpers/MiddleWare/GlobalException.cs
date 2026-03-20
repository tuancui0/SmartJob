using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using System;
using System.Text.Json;
using System.Threading.Tasks;
using api.Helpers;

namespace api.Helpers.MiddleWare
{
    public class GlobalException
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalException> _logger;
        private readonly IHostEnvironment _env;  // Dùng IHostEnvironment thay vì IWebHostEnvironment

        public GlobalException(RequestDelegate next, ILogger<GlobalException> logger, IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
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
            _logger.LogError(exception, "Lỗi: {Message}", exception.Message);

            var response = context.Response;
            response.ContentType = "application/json";
            response.StatusCode = 500;

            var apiResponse = new ApiResponse<object>
            {
                StatusCode = 500,
                Success = false
            };

            if (_env.IsDevelopment())  // IHostEnvironment cũng có IsDevelopment()
            {
                apiResponse.Message = exception.Message;
                apiResponse.Data = new
                {
                    exception.StackTrace,
                    InnerException = exception.InnerException?.Message
                };
                apiResponse.Errors = new List<string> { exception.Message };
            }
            else
            {
                apiResponse.Message = "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.";
            }

            var jsonResponse = JsonSerializer.Serialize(apiResponse, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await response.WriteAsync(jsonResponse);
        }
    }
}