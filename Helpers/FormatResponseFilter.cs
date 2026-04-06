using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using api.Helpers;
using System.Threading.Tasks;
using System.Reflection;
namespace api.Helpers
{
    public class FormatResponseFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executedContext = await next();

            // Nếu có exception, để GlobalExceptionMiddleware xử lý
            if (executedContext.Exception != null)
                return;

            // Xử lý response thành công
            if (executedContext.Result is ObjectResult objectResult)
            {
                var statusCode = objectResult.StatusCode ?? 200;
                var wrapped = new ApiResponse<object>
                {
                    StatusCode = statusCode,
                    Success = statusCode >= 200 && statusCode < 300,
                    Message = TryGetMessage(objectResult.Value) ?? GetDefaultMessage(statusCode),
                    Data = objectResult.Value
                };

                executedContext.Result = new ObjectResult(wrapped)
                {
                    StatusCode = statusCode
                };
            }
            else if (executedContext.Result is StatusCodeResult statusCodeResult)
            {
                var wrapped = new ApiResponse<object>
                {
                    StatusCode = statusCodeResult.StatusCode,
                    Success = statusCodeResult.StatusCode >= 200 && statusCodeResult.StatusCode < 300,
                    Message = GetDefaultMessage(statusCodeResult.StatusCode)
                };

                executedContext.Result = new ObjectResult(wrapped)
                {
                    StatusCode = statusCodeResult.StatusCode
                };
            }
        }

        private static string? TryGetMessage(object? value)
        {
            if (value == null) return null;
            if (value is string text) return text;

            var property = value.GetType().GetProperty("Message", BindingFlags.Public | BindingFlags.Instance);
            return property?.PropertyType == typeof(string)
                ? property.GetValue(value) as string
                : null;
        }

        private string GetDefaultMessage(int statusCode)
        {
            return statusCode switch
            {
                200 => "Success",
                201 => "Created successfully",
                204 => "No content",
                400 => "Bad request",
                401 => "Unauthorized",
                403 => "Forbidden",
                404 => "Not found",
                500 => "Internal server error",
                _ => "Completed"
            };
        }
    }
}
