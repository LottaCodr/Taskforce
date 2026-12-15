using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskForge.Domain.Labels;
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

        // Plain many-to-many through the TaskLabels join table; the aggregate
        // holds label ids in memory and the join rows are managed by EF.
        builder.HasMany(x => x.Labels)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "TaskLabels",
                j => j.HasOne<Label>().WithMany().HasForeignKey("LabelId"),
                j => j.HasOne<TaskItem>().WithMany().HasForeignKey("TaskItemId"),
                j =>
                {
                    j.HasKey("TaskItemId", "LabelId");
                    j.ToTable("TaskLabels");
                });

        builder.Ignore(x => x.DomainEvents);
    }
}
