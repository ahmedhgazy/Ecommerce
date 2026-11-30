using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;
using System.Text.Json;

namespace EcommerceApi.Api.Filters
{
    public class UserActionLoggingFilter(ILogger<UserActionLoggingFilter> logger) : IAsyncActionFilter
    {
        private readonly ILogger<UserActionLoggingFilter> _logger = logger;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var stopwatch = Stopwatch.StartNew();
            
            // Capture User Info
            var user = context.HttpContext.User.Identity?.IsAuthenticated == true
                ? context.HttpContext.User.Identity.Name ?? "Authenticated User"
                : "Anonymous";

            // Capture Action Info
            var controllerName = context.RouteData.Values["controller"];
            var actionName = context.RouteData.Values["action"];
            var actionArguments = context.ActionArguments;

            _logger.LogInformation("User {User} started executing {Controller}.{Action} with arguments: {@Arguments}", 
                user, controllerName, actionName, actionArguments);

            // Execute the Action
            var resultContext = await next();

            stopwatch.Stop();

            // Capture Reuslt Info
            var statusCode = resultContext.HttpContext.Response.StatusCode;
            
            if (resultContext.Exception != null)
            {
                 _logger.LogError(resultContext.Exception, "User {User} failed executing {Controller}.{Action} in {Elapsed}ms. Error: {ErrorMessage}",
                     user, controllerName, actionName, stopwatch.ElapsedMilliseconds, resultContext.Exception.Message);
            }
            else
            {
                _logger.LogInformation("User {User} finished executing {Controller}.{Action} with status {StatusCode} in {Elapsed}ms",
                    user, controllerName, actionName, statusCode, stopwatch.ElapsedMilliseconds);
            }
        }
    }
}
