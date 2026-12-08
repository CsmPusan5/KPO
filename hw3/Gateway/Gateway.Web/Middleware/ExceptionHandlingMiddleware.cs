using Gateway.Entity.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Web.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug("Request aborted by client: {Method} {Path}",
                ctx.Request.Method, ctx.Request.Path);
        }
        catch (Exception ex)
        {
            await WriteProblemAsync(ctx, ex);
        }
    }

    private async Task WriteProblemAsync(HttpContext ctx, Exception ex)
    {
        var (status, title) = Map(ex);

        if (status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(ex, "Unhandled exception: {Method} {Path}",
                ctx.Request.Method, ctx.Request.Path);
        else
            _logger.LogInformation("{Type}: {Message}",
                ex.GetType().Name, ex.Message);

        if (ctx.Response.HasStarted)
        {
            _logger.LogWarning("Response already started; cannot write ProblemDetails.");
            return;
        }

        var problem = new ProblemDetails
        {
            Type = $"https://httpstatuses.io/{status}",
            Title = title,
            Status = status,
            Detail = ex.Message,
            Instance = ctx.Request.Path
        };
        problem.Extensions["traceId"] = ctx.TraceIdentifier;

        ctx.Response.Clear();
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsJsonAsync(problem);
    }

    private static (int Status, string Title) Map(Exception ex) => ex switch
    {
        DownstreamNotFoundException nf
            => (StatusCodes.Status404NotFound, $"{nf.ServiceName}: resource not found"),

        DownstreamUnavailableException un
            => (StatusCodes.Status502BadGateway, $"{un.ServiceName}: service unavailable"),

        BadHttpRequestException
            => (StatusCodes.Status400BadRequest, "Malformed request"),

        _ when ex.GetType().Name == "DomainException"
            => (StatusCodes.Status400BadRequest, "Invalid request"),

        _ => (StatusCodes.Status500InternalServerError, "Internal server error")
    };
}