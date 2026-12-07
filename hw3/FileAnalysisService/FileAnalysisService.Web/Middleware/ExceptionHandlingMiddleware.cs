using FileAnalysisService.Entity.Exceptions;
using FileAnalysisService.UseCases.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace FileAnalysisService.Web.Middleware;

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
            Detail = status >= StatusCodes.Status500InternalServerError
                ? "Unexpected server error. Please retry or contact support."
                : ex.Message,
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
        ArtifactUnavailableException { IsNotFound: true }
            => (StatusCodes.Status404NotFound, "Artifact not found"),

        ArtifactUnavailableException { IsNotFound: false }
            => (StatusCodes.Status502BadGateway, "File Storing Service unavailable"),

        EntityNotFoundException
            => (StatusCodes.Status404NotFound, "Resource not found"),

        BadHttpRequestException
            => (StatusCodes.Status400BadRequest, "Malformed request"),

        _ when TryGetUniqueViolation(ex)
            => (StatusCodes.Status409Conflict, "Report already exists for this submission"),

        DomainException
            => (StatusCodes.Status400BadRequest, "Invalid request"),

        _ => (StatusCodes.Status500InternalServerError, "Internal server error")
    };

    private static bool TryGetUniqueViolation(Exception ex)
    {
        for (var cur = ex; cur is not null; cur = cur.InnerException)
        {
            var type = cur.GetType();
            if (type.FullName != "Npgsql.PostgresException") continue;

            var sqlState = type.GetProperty("SqlState")?.GetValue(cur) as string;
            if (sqlState == "23505") return true;
        }
        return false;
    }
}