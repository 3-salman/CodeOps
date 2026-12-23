using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Maintenance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public sealed class CopyRepairRecordConfiguration : IEntityTypeConfiguration<CopyRepairRecord>
{
    public void Configure(EntityTypeBuilder<CopyRepairRecord> builder)
    {
        builder.ToTable("CopyRepairRecords", t =>
        {
            t.HasCheckConstraint("CK_CopyRepairs_ValidDateRange", "\"EndAt\" > \"StartAt\"");
            t.HasCheckConstraint("CK_CopyRepairs_Cost_NonNegative", "\"Cost\" >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BookCopyId).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.Property(x => x.StartAt).IsRequired();
        builder.Property(x => x.EndAt).IsRequired();
        builder.Property(x => x.Cost).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);

        builder.HasIndex(x => new { x.BookCopyId, x.Status });

        builder.HasOne<BookCopy>()
            .WithMany()
            .HasForeignKey(x => x.BookCopyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
