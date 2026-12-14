namespace TaskForge.Application.Common.Outbox;

/// <summary>
/// A domain event that has been durably stored alongside the state change that
/// produced it, waiting to be relayed to the bus/in-process handlers.
/// </summary>
public class OutboxMessage
{
    public long Id { get; set; }

    /// <summary>Full type name of the serialized event, used to deserialize.</summary>
    public string Type { get; set; } = default!;

    public string Payload { get; set; } = default!;

    public DateTime OccurredOn { get; set; }

    public DateTime? ProcessedOn { get; set; }

    public string? Error { get; set; }

    public int RetryCount { get; set; }
}
