using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskForge.Application.Common.Idempotency;

namespace TaskForge.Infrastructure.Persistence.Configurations;

public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyKeys");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Key)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.Scope)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.RequestHash)
            .IsRequired()
            .HasMaxLength(64);

        // The unique index is the concurrency arbiter for duplicate requests.
        builder.HasIndex(x => new { x.Key, x.Scope })
            .IsUnique();
    }
}
