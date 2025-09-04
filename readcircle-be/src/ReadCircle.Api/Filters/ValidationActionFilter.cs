using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using ReadCircle.Core.DTOs.Common;

namespace ReadCircle.Api.Filters;

public class ValidationActionFilter : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            
            var response = new ApiResponse<object>
            {
                Success = false,
                Errors = errors,
                Message = "Validation failed"
            };
            
            context.Result = new BadRequestObjectResult(response);
        }
    }
}