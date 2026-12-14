using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskForge.Domain.Tasks;

namespace TaskForge.Infrastructure.Persistence.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(4000);

        // Concurrency guard for per-project task numbering: two racing requests
        // cannot both claim the same PROJECT-KEY number.
        builder.HasIndex(x => new { x.ProjectId, x.TaskNumber })
            .IsUnique();

        builder.Ignore(x => x.DomainEvents);
    }
}
