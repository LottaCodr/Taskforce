using System.Text.Json;
using MediatR;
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
/// processed. Every row is claimed through <see cref="OutboxQueue"/> with a
/// lease, so multiple dispatcher instances (or a crashed-and-restarted one)
/// cannot relay the same event twice. Swap this class for a queue poller
/// (RabbitMQ, Service Bus, Kafka) without touching a single handler — that is
/// the point of the outbox.
/// </summary>
public sealed class OutboxDispatcher : BackgroundService
{
    private const int BatchSize = 20;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxDispatcher> _logger;

    /// <summary>Stable per-process identity, recorded on every lease.</summary>
    private readonly string _owner = $"{Environment.MachineName}:{Guid.NewGuid():N}";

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
        var queue = new OutboxQueue(db);

        for (var i = 0; i < BatchSize; i++)
        {
            var message = await queue.ClaimNextAsync(_owner, DateTime.UtcNow, cancellationToken);

            if (message is null)
            {
                break;
            }

            var eventType = Type.GetType(message.Type);

            if (eventType is null)
            {
                await queue.MarkDeadAsync(
                    message.Id,
                    $"Unknown event type '{message.Type}'.",
                    DateTime.UtcNow,
                    cancellationToken);
                continue;
            }

            var domainEvent = JsonSerializer.Deserialize(message.Payload, eventType);

            if (domainEvent is null)
            {
                await queue.MarkDeadAsync(
                    message.Id,
                    "Event payload could not be deserialized.",
                    DateTime.UtcNow,
                    cancellationToken);
                continue;
            }

            try
            {
                await mediator.Publish(domainEvent, cancellationToken);

                await queue.MarkProcessedAsync(message.Id, DateTime.UtcNow, cancellationToken);

                _logger.LogDebug("Dispatched {EventType} ({MessageId})", message.Type, message.Id);
            }
            catch (Exception ex)
            {
                await queue.ReleaseAsync(message.Id, ex.Message, cancellationToken);

                _logger.LogWarning(
                    ex,
                    "Failed to dispatch {EventType} ({MessageId}); lease released for retry (cap {MaxRetries})",
                    message.Type,
                    message.Id,
                    OutboxQueue.MaxRetries);
            }
        }
    }
}
