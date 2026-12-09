using AssetManagement.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Middleware;

public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug(
                "API request cancelled. TraceId: {TraceId}",
                context.TraceIdentifier);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception)
    {
        var (status, title) = exception switch
        {
            EntityNotFoundException =>
                (404, "Resource not found"),

            BusinessValidationException =>
                (400, "Business validation failed"),

            ConcurrencyConflictException =>
                (409, "Concurrency conflict"),

            BusinessConflictException =>
                (409, "Business conflict"),

            BadHttpRequestException =>
                (400, "Invalid request"),

            _ =>
                (500, "Internal server error")
        };

        if (status >= 500)
        {
            logger.LogError(
                exception,
                "Unhandled API exception. TraceId: {TraceId}",
                context.TraceIdentifier);
        }
        else
        {
            logger.LogWarning(
                "API request rejected. Status: {Status}, TraceId: {TraceId}",
                status,
                context.TraceIdentifier);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status >= 500
                ? "An unexpected error occurred."
                : exception.Message,
            Instance = context.Request.Path.Value,
            Type = $"urn:eams:error:{status}"
        };

        problem.Extensions["traceId"] =
            context.TraceIdentifier;

        context.Response.Clear();
        context.Response.StatusCode = status;

        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
