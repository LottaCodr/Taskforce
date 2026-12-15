using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Idempotency;
using TaskForge.Application.Common.Outbox;
using TaskForge.Domain.Comments;
using TaskForge.Domain.Labels;
using TaskForge.Domain.Projects;
using TaskForge.Domain.Tasks;
using TaskForge.Domain.Users;

namespace TaskForge.Application.Common.Abstractions;

/// <summary>
/// The only persistence contract the application layer knows about.
/// Infrastructure implements it; the application never references EF types
/// beyond DbSet/IQueryable.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }

    DbSet<Project> Projects { get; }

    DbSet<ProjectMember> ProjectMembers { get; }

    DbSet<TaskItem> Tasks { get; }

    DbSet<TaskComment> TaskComments { get; }

    DbSet<Label> Labels { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
