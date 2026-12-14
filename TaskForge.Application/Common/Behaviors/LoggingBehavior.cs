using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace TaskForge.Application.Common.Behaviors;

/// <summary>
/// Outer-most pipeline behavior: logs every command/query that passes through
/// the mediator, including ones that fail validation downstream.
/// </summary>
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger) => _logger = logger;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;

        _logger.LogInformation("Handling {Request}", name);

        var stopwatch = Stopwatch.StartNew();
        var response = await next();
        stopwatch.Stop();

        _logger.LogInformation("Handled {Request} in {ElapsedMilliseconds} ms", name, stopwatch.ElapsedMilliseconds);

        return response;
    }
}
