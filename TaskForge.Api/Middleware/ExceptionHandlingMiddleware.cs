using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Domain.Common;

namespace TaskForge.Api.Middleware;

/// <summary>
/// Translates exceptions thrown anywhere in the pipeline into RFC 7807
/// problem details. Handlers never write try/catch for expected failures,
/// and the HTTP contract lives in exactly one place.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (Exception exception)
        {
            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (status, title, code, message, errors) = exception switch
        {
            ValidationException validation => (
                HttpStatusCode.BadRequest,
                "Validation failed",
                "validation_failed",
                "One or more validation errors occurred.",
                validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

            DomainException domain => (
                HttpStatusCode.UnprocessableEntity,
                "Business rule violated",
                "business_rule_violated",
                domain.Message,
                null),

            NotFoundException notFound => (
                HttpStatusCode.NotFound,
                "Not found",
                "not_found",
                notFound.Message,
                null),

            ForbiddenException forbidden => (
                HttpStatusCode.Forbidden,
                "Forbidden",
                "forbidden",
                forbidden.Message,
                null),

            UnauthorizedAccessException unauthorized => (
                HttpStatusCode.Unauthorized,
                "Unauthorized",
                "unauthorized",
                unauthorized.Message,
                null),

            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred",
                "internal_error",
                "An unexpected error occurred. Reference the correlation id and contact support.",
                null)
        };

        if (status == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Path}", context.Request.Path);
        }
        else
        {
            _logger.LogInformation(exception, "Request failed with {StatusCode} on {Path}", (int)status, context.Request.Path);
        }

        var problem = new ProblemDetails
        {
            Status = (int)status,
            Title = title,
            Detail = message,
            Instance = context.Request.Path,
        };

        problem.Extensions["code"] = code;

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
