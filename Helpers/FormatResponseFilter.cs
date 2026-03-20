using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using api.Helpers;
using System.Threading.Tasks;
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
                var wrapped = new ApiResponse<object>
                {
                    StatusCode = objectResult.StatusCode ?? 200,
                    Success = true,
                    Message = "Success",
                    Data = objectResult.Value
                };

                executedContext.Result = new ObjectResult(wrapped)
                {
                    StatusCode = objectResult.StatusCode ?? 200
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