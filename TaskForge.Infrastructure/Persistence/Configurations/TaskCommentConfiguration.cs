using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskForge.Domain.Comments;

namespace TaskForge.Infrastructure.Persistence.Configurations;

public class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("TaskComments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Body)
            .IsRequired()
            .HasMaxLength(2000);

        // TaskItemId/AuthorId are plain columns (no navigation), like
        // TaskItem.ProjectId: queries always arrive with the task in hand.
        builder.HasIndex(x => x.TaskItemId);

        builder.HasIndex(x => x.AuthorId);

        builder.Ignore(x => x.DomainEvents);
    }
}
