using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskForge.Application.Common.Abstractions;

namespace TaskForge.Infrastructure.Persistence.Outbox;

/// <summary>
/// Relays durably stored domain events to in-process MediatR handlers.
///
/// The write side (state + outbox row in one transaction) is the source of
/// truth; this reader only turns rows into notifications and marks them
/// processed. Swap this class for a queue poller (RabbitMQ, Service Bus,
/// Kafka) without touching a single handler — that is the point of the outbox.
/// </summary>
public sealed class OutboxDispatcher : BackgroundService
{
    private static readonly int MaxRetries = 5;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxDispatcher> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(2);

    public OutboxDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox dispatch iteration failed");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedOn == null && m.RetryCount < MaxRetries)
            .OrderBy(m => m.Id)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var message in pending)
        {
            var eventType = Type.GetType(message.Type);

            if (eventType is null)
            {
                message.Error = $"Unknown event type '{message.Type}'.";
                message.ProcessedOn = DateTime.UtcNow;
                continue;
            }

            var domainEvent = JsonSerializer.Deserialize(message.Payload, eventType);

            if (domainEvent is null)
            {
                message.Error = "Event payload could not be deserialized.";
                message.ProcessedOn = DateTime.UtcNow;
                continue;
            }

            try
            {
                await mediator.Publish(domainEvent, cancellationToken);

                message.ProcessedOn = DateTime.UtcNow;
                message.Error = null;

                _logger.LogDebug("Dispatched {EventType} ({MessageId})", message.Type, message.Id);
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Error = ex.Message;

                _logger.LogWarning(
                    ex,
                    "Failed to dispatch {EventType} ({MessageId}); retry {RetryCount}/{MaxRetries}",
                    message.Type,
                    message.Id,
                    message.RetryCount,
                    MaxRetries);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
