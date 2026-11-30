using System.Net;
using System.Text.Json;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Infrastructure.Helpers;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Api.Middleware;

public class ExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlerMiddleware> _logger;

    public ExceptionHandlerMiddleware(RequestDelegate next, ILogger<ExceptionHandlerMiddleware> logger)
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
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = exception switch
        {
            DbUpdateConcurrencyException => new
            {
                StatusCode = (int)HttpStatusCode.Conflict,
                Response = ApiResponse<object>.ErrorResponse("The record was modified by another request. Please refresh and try again.")
            },
            DbUpdateException dbEx when DbExceptionHelper.IsUniqueConstraintViolation(dbEx) => new
            {
                StatusCode = (int)HttpStatusCode.Conflict,
                Response = ApiResponse<object>.ErrorResponse("A duplicate record already exists.")
            },
            DbUpdateException => new
            {
                StatusCode = (int)HttpStatusCode.BadRequest,
                Response = ApiResponse<object>.ErrorResponse("Database operation failed. Please check your input.")
            },
            InvalidOperationException => new
            {
                StatusCode = (int)HttpStatusCode.BadRequest,
                Response = ApiResponse<object>.ErrorResponse(exception.Message)
            },
            UnauthorizedAccessException => new
            {
                StatusCode = (int)HttpStatusCode.Unauthorized,
                Response = ApiResponse<object>.ErrorResponse("Unauthorized")
            },
            KeyNotFoundException => new
            {
                StatusCode = (int)HttpStatusCode.NotFound,
                Response = ApiResponse<object>.ErrorResponse("Resource not found")
            },
            _ => new
            {
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Response = ApiResponse<object>.ErrorResponse("An error occurred while processing your request")
            }
        };

        context.Response.StatusCode = response.StatusCode;
        
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        
        await context.Response.WriteAsync(JsonSerializer.Serialize(response.Response, options));
    }
}

public static class ExceptionHandlerMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ExceptionHandlerMiddleware>();
    }
}
