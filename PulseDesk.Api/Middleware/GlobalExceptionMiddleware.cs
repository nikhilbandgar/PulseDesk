using System.Net;
using System.Security.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PulseDesk.Api.Middleware;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception while processing {Path}", context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (statusCode, title, detail) = ex switch
        {
            AuthenticationException => (
                HttpStatusCode.Unauthorized,
                "Authentication Failed",
                ex.Message),

            UnauthorizedAccessException => (
                HttpStatusCode.Forbidden,
                "Access Denied",
                ex.Message),

            KeyNotFoundException => (
                HttpStatusCode.NotFound,
                "Resource Not Found",
                ex.Message),

            InvalidOperationException => (
                HttpStatusCode.BadRequest,
                "Business Rule Violation",
                ex.Message),

            DbUpdateConcurrencyException => (
                HttpStatusCode.Conflict,
                "Concurrency Conflict",
                "This ticket was modified by another user. Refresh the board and try again."),

            _ => (
                HttpStatusCode.InternalServerError,
                "Server Error",
                "An unexpected error occurred. Please contact support.")
        };

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;
        return context.Response.WriteAsJsonAsync(problem);
    }
}