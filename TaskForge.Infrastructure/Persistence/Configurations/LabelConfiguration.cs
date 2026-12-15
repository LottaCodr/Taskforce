using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskForge.Domain.Labels;

namespace TaskForge.Infrastructure.Persistence.Configurations;

public class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> builder)
    {
        builder.ToTable("Labels");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Color)
            .HasMaxLength(32);

        // Label names are unique within a project; the index is the arbiter.
        builder.HasIndex(x => new { x.ProjectId, x.Name })
            .IsUnique();

        builder.Ignore(x => x.DomainEvents);
    }
}
