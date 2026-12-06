using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common.Exceptions;

namespace RiadNova.Web.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (NotFoundException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, "Not Found", ex.Message);
        }
        catch (SqlException ex) when (HasConcurrencyConflict(ex))
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Booking conflict",
                "Another booking changed the same rooms. Please review availability and try again.");
        }
        catch (DbUpdateException ex) when (HasConcurrencyConflict(ex))
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Booking conflict",
                "Another booking changed the same rooms. Please review availability and try again.");
        }
        catch (BusinessRuleException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Business rule violation", ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "Server error",
                "An unexpected error occurred. Please try again later.");
        }
    }

    private static bool HasConcurrencyConflict(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sql && sql.Number is 1205 or 3960)
                return true;
        }

        return false;
    }

    private static async Task WriteProblemAsync(HttpContext context, int status, string title, string detail)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = status;

        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.ContentType = "application/problem+json";
            var payload = JsonSerializer.Serialize(new
            {
                type = $"https://httpstatuses.io/{status}",
                title,
                status,
                detail
            });
            await context.Response.WriteAsync(payload);
            return;
        }

        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync(detail);
    }
}
