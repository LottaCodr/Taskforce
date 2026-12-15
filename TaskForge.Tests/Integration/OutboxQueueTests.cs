using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Outbox;
using TaskForge.Infrastructure.Persistence;
using TaskForge.Infrastructure.Persistence.Outbox;
using Xunit;

namespace TaskForge.Tests.Integration;

/// <summary>
/// Exercises the lease semantics of <see cref="OutboxQueue"/> against a real
/// SQLite database. The affected-row count of the conditional UPDATE is what
/// makes two dispatcher instances safe; these tests pin exactly that.
/// </summary>
public class OutboxQueueTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<TaskForgeDbContext> _options;

    public OutboxQueueTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<TaskForgeDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = new TaskForgeDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private async Task<long> SeedMessageAsync()
    {
        await using var db = new TaskForgeDbContext(_options);

        var message = new OutboxMessage
        {
            Type = "TaskForge.Domain.Tasks.Events.TaskCreatedEvent",
            Payload = "{}",
            OccurredOn = DateTime.UtcNow
        };

        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        return message.Id;
    }

    [Fact]
    public async Task A_claimed_message_cannot_be_claimed_again_until_the_lease_expires()
    {
        var id = await SeedMessageAsync();
        await using var db = new TaskForgeDbContext(_options);
        var queue = new OutboxQueue(db);

        var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        var first = await queue.ClaimNextAsync("instance-a", now, CancellationToken.None);
        Assert.NotNull(first);
        Assert.Equal(id, first!.Id);
        Assert.Equal("instance-a", first.Owner);

        // A second instance polls while the lease is held: nothing for it.
        var second = await queue.ClaimNextAsync("instance-b", now.AddSeconds(1), CancellationToken.None);
        Assert.Null(second);
    }

    [Fact]
    public async Task A_stale_lease_is_reclaimed_by_another_instance()
    {
        var id = await SeedMessageAsync();
        await using var db = new TaskForgeDbContext(_options);
        var queue = new OutboxQueue(db);

        var t0 = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        var first = await queue.ClaimNextAsync("crashed-instance", t0, CancellationToken.None);
        Assert.NotNull(first);

        // The original holder crashed; after the lease duration another
        // instance takes over.
        var later = t0 + OutboxQueue.LeaseDuration + TimeSpan.FromSeconds(1);

        var reclaimed = await queue.ClaimNextAsync("instance-b", later, CancellationToken.None);
        Assert.NotNull(reclaimed);
        Assert.Equal(id, reclaimed!.Id);
        Assert.Equal("instance-b", reclaimed.Owner);
    }

    [Fact]
    public async Task Failing_dispatch_releases_the_lease_and_counts_a_retry()
    {
        await SeedMessageAsync();
        await using var db = new TaskForgeDbContext(_options);
        var queue = new OutboxQueue(db);

        var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        var message = await queue.ClaimNextAsync("instance-a", now, CancellationToken.None);
        Assert.NotNull(message);

        await queue.ReleaseAsync(message!.Id, "handler exploded", CancellationToken.None);

        // The row is immediately claimable again, with the retry counted.
        var again = await queue.ClaimNextAsync("instance-a", now.AddSeconds(1), CancellationToken.None);
        Assert.NotNull(again);
        Assert.Equal(1, again!.RetryCount);
        Assert.Equal("handler exploded", again.Error);
    }

    [Fact]
    public async Task A_processed_message_is_never_claimed_again()
    {
        await SeedMessageAsync();
        await using var db = new TaskForgeDbContext(_options);
        var queue = new OutboxQueue(db);

        var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        var message = await queue.ClaimNextAsync("instance-a", now, CancellationToken.None);
        Assert.NotNull(message);

        await queue.MarkProcessedAsync(message!.Id, now.AddSeconds(1), CancellationToken.None);

        var again = await queue.ClaimNextAsync("instance-b", now.AddHours(1), CancellationToken.None);
        Assert.Null(again);
    }
}
