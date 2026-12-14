using MediatR;

namespace TaskForge.Domain.Common;

/// <summary>
/// A fact that something meaningful happened in the domain.
/// Implements <see cref="INotification"/> so the outbox dispatcher can relay it
/// through MediatR to any number of interested handlers.
/// </summary>
public abstract class DomainEvent : INotification
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
