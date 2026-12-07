using FileStoringService.Entity.Exceptions;
using FileStoringService.UseCases.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace FileStoringService.Web.Middleware;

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
        EntityNotFoundException
            => (StatusCodes.Status404NotFound, "Resource not found"),

        BadHttpRequestException
            => (StatusCodes.Status400BadRequest, "Malformed request"),

        // StorageLimitExceeded обёрнут в DomainException → ищем по цепочке InnerException.
        _ when ContainsInner<StorageLimitExceededException>(ex)
            => (StatusCodes.Status413PayloadTooLarge, "File too large"),

        // Postgres unique violation (23505) → 409 Conflict.
        // Страховка на случай гонки, если проверка в UseCase не сработала.
        _ when TryGetUniqueViolation(ex, out _)
            => (StatusCodes.Status409Conflict, "Duplicate value for unique constraint"),

        DomainException
            => (StatusCodes.Status400BadRequest, "Invalid request"),

        _ => (StatusCodes.Status500InternalServerError, "Internal server error")
    };

    private static bool ContainsInner<T>(Exception ex) where T : Exception
    {
        for (var cur = ex; cur is not null; cur = cur.InnerException)
            if (cur is T) return true;
        return false;
    }

    /// <summary>
    /// Ищет в цепочке исключений Npgsql.PostgresException с SqlState == "23505".
    /// Через рефлексию, чтобы Web не зависел от пакета Npgsql напрямую.
    /// </summary>
    private static bool TryGetUniqueViolation(Exception ex, out string? constraint)
    {
        constraint = null;
        for (var cur = ex; cur is not null; cur = cur.InnerException)
        {
            var type = cur.GetType();
            if (type.FullName != "Npgsql.PostgresException") continue;

            var sqlStateProp = type.GetProperty("SqlState");
            if (sqlStateProp?.GetValue(cur) is not string sqlState || sqlState != "23505")
                continue;

            var constraintProp = type.GetProperty("ConstraintName");
            constraint = constraintProp?.GetValue(cur) as string;
            return true;
        }
        return false;
    }
}