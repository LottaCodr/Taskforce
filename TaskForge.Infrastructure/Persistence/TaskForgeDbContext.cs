using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Idempotency;
using TaskForge.Application.Common.Outbox;
using TaskForge.Domain.Common;
using TaskForge.Domain.Comments;
using TaskForge.Domain.Labels;
using TaskForge.Domain.Projects;
using TaskForge.Domain.Tasks;
using TaskForge.Domain.Users;

namespace TaskForge.Infrastructure.Persistence;

/// <summary>
/// EF Core context implementing the application's persistence contract.
///
/// The important part is SaveChanges(Async): domain events are serialized into
/// the OutboxMessages table *inside the same transaction* as the state change
/// that produced them. A crash between "state saved" and "event published"
/// therefore cannot lose an event, and a failed state change cannot publish an
/// event. This is the transactional outbox pattern.
/// </summary>
public class TaskForgeDbContext : DbContext, IApplicationDbContext
{
    public TaskForgeDbContext(DbContextOptions<TaskForgeDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<TaskComment> TaskComments => Set<TaskComment>();

    public DbSet<Label> Labels => Set<Label>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskForgeDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction = await Database.BeginTransactionAsync(cancellationToken);

        // Save first so identity columns are populated before events are serialized.
        var result = await base.SaveChangesAsync(cancellationToken);

        var messages = CollectDomainEvents();

        if (messages.Count > 0)
        {
            OutboxMessages.AddRange(messages);
            await base.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public override int SaveChanges()
    {
        using IDbContextTransaction transaction = Database.BeginTransaction();

        var result = base.SaveChanges();

        var messages = CollectDomainEvents();

        if (messages.Count > 0)
        {
            OutboxMessages.AddRange(messages);
            base.SaveChanges();
        }

        transaction.Commit();

        return result;
    }

    private List<OutboxMessage> CollectDomainEvents()
    {
        var messages = new List<OutboxMessage>();

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            var entity = entry.Entity;

            var events = entity.DomainEvents.ToList();

            if (events.Count == 0)
            {
                continue;
            }

            foreach (var domainEvent in events)
            {
                messages.Add(new OutboxMessage
                {
                    Type = domainEvent.GetType().FullName!,
                    Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                    OccurredOn = domainEvent.OccurredOn
                });
            }

            entity.ClearDomainEvents();
        }

        return messages;
    }
}
