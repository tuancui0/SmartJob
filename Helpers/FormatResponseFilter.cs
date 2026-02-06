// Trong folder Helpers hoặc Filters
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using api.Helpers;
public class FormatResponseFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();

        if (executed.Result is ObjectResult objectResult)
        {
            // Wrap response nếu cần
            var wrapped = new ApiResponse
            {
                Success = true,
                Data = objectResult.Value,
                Message = "Success"
            };
            objectResult.Value = wrapped;
        }
    }
}