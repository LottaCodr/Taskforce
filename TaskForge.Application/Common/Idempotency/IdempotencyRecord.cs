namespace TaskForge.Application.Common.Idempotency;

/// <summary>
/// The stored outcome of one Idempotency-Key scoped request. A row with a
/// null StatusCode is in flight (owned by one request); a completed row is
/// replayed verbatim for any repeat of the same key, scope and payload.
/// </summary>
public class IdempotencyRecord
{
    public long Id { get; set; }

    /// <summary>Client-supplied Idempotency-Key header value.</summary>
    public string Key { get; set; } = default!;

    /// <summary>METHOD path:user - keeps keys distinct per user and action.</summary>
    public string Scope { get; set; } = default!;

    /// <summary>SHA-256 of the request body; same key + different body is rejected.</summary>
    public string RequestHash { get; set; } = default!;

    /// <summary>Null while the request is in flight.</summary>
    public int? StatusCode { get; set; }

    public string? ResponseBody { get; set; }

    public DateTime CreatedAt { get; set; }
}
