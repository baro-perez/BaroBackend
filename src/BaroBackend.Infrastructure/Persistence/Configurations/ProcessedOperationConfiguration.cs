using BaroBackend.Domain.Metagame;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BaroBackend.Infrastructure.Persistence.Configurations;

public sealed class ProcessedOperationConfiguration : IEntityTypeConfiguration<ProcessedOperation>
{
    public const string TableName = "processed_operations";
    public const string PkConstraintName = "pk_" + TableName;

    public void Configure(EntityTypeBuilder<ProcessedOperation> builder)
    {
        builder.ToTable(TableName);
        builder
            .HasKey(e => new { e.Id, e.PlayerId })
            .HasName(PkConstraintName);
        builder.HasOne<Player>().WithMany()
            .HasForeignKey(e => e.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Immutability for every property
        builder.Property(e => e.Id).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(e => e.PlayerId).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(e => e.RequestHash).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(e => e.StatusCode).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(e => e.ResponseBody).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(e => e.ResponseLocation).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(e => e.CreatedAt).Metadata
            .SetAfterSaveBehavior(PropertySaveBehavior.Throw);
    }
}
