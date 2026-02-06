using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace api.Helpers.Middleware
{
    public class FormatResponse : IActionFilter
    {
        public void OnActionExecuted(ActionExecutedContext context)
        {
            if (context.Result is ObjectResult result)
            {

                ApiResponse res = new ApiResponse
                {
                    StatusCode = result.StatusCode ?? 200,
                    Data = result.Value,
                    Message = result.StatusCode >= 200 && result.StatusCode < 300 ? "Request Successful" : "Occurr..."
                };
                context.Result = new ObjectResult(res)
                {
                    StatusCode = result.StatusCode
                };
            }
        }

        public void OnActionExecuting(ActionExecutingContext context)
        {
        }
    }
}