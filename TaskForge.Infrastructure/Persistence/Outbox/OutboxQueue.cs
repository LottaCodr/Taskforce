using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Outbox;

namespace TaskForge.Infrastructure.Persistence.Outbox;

/// <summary>
/// Lease-based claim/release operations on the outbox table.
///
/// Every state transition is a conditional UPDATE and the affected-row count
/// is the claim: two dispatcher instances racing for the same row can never
/// both win, because only one UPDATE can satisfy
/// `WHERE ProcessedOn IS NULL AND (ProcessingOn IS NULL OR stale)`.
/// A crashed instance simply stops renewing; its lease expires and another
/// instance reclaims the row.
/// </summary>
public sealed class OutboxQueue
{
    public const int MaxRetries = 5;

    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);

    private readonly IApplicationDbContext _db;

    public OutboxQueue(IApplicationDbContext db) => _db = db;

    /// <summary>
    /// Claims the next unclaimed (or lease-expired) pending message for
    /// <paramref name="owner"/>, or returns null when nothing is available.
    /// </summary>
    public async Task<OutboxMessage?> ClaimNextAsync(string owner, DateTime now, CancellationToken cancellationToken)
    {
        var staleCutoff = now - LeaseDuration;

        var candidates = await _db.OutboxMessages
            .Where(m => m.ProcessedOn == null
                && m.RetryCount < MaxRetries
                && (m.ProcessingOn == null || m.ProcessingOn < staleCutoff))
            .OrderBy(m => m.Id)
            .Take(20)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        foreach (var id in candidates)
        {
            // The conditional UPDATE is the arbiter: affected == 1 means this
            // caller owns the row; affected == 0 means someone else won.
            var claimed = await _db.OutboxMessages
                .Where(m => m.Id == id
                    && m.ProcessedOn == null
                    && (m.ProcessingOn == null || m.ProcessingOn < staleCutoff))
                .ExecuteUpdateAsync(
                    s => s
                        .SetProperty(m => m.ProcessingOn, now)
                        .SetProperty(m => m.Owner, owner),
                    cancellationToken);

            if (claimed == 1)
            {
                return await _db.OutboxMessages
                    .AsNoTracking()
                    .FirstAsync(m => m.Id == id, cancellationToken);
            }
        }

        return null;
    }

    /// <summary>Successful dispatch: the row leaves the pipeline for good.</summary>
    public Task MarkProcessedAsync(long id, DateTime now, CancellationToken cancellationToken) =>
        _db.OutboxMessages
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(m => m.ProcessedOn, now)
                    .SetProperty(m => m.ProcessingOn, (DateTime?)null)
                    .SetProperty(m => m.Owner, (string?)null)
                    .SetProperty(m => m.Error, (string?)null),
                cancellationToken);

    /// <summary>
    /// Failed dispatch: release the lease so another attempt can pick the row
    /// up, and count the retry.
    /// </summary>
    public Task ReleaseAsync(long id, string error, CancellationToken cancellationToken) =>
        _db.OutboxMessages
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(m => m.RetryCount, m => m.RetryCount + 1)
                    .SetProperty(m => m.Error, error)
                    .SetProperty(m => m.ProcessingOn, (DateTime?)null)
                    .SetProperty(m => m.Owner, (string?)null),
                cancellationToken);

    /// <summary>
    /// Unrecoverable message (unknown type, unreadable payload): dead-letter
    /// it with the error recorded instead of retrying forever.
    /// </summary>
    public Task MarkDeadAsync(long id, string error, DateTime now, CancellationToken cancellationToken) =>
        _db.OutboxMessages
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(m => m.ProcessedOn, now)
                    .SetProperty(m => m.ProcessingOn, (DateTime?)null)
                    .SetProperty(m => m.Owner, (string?)null)
                    .SetProperty(m => m.Error, error),
                cancellationToken);
}
