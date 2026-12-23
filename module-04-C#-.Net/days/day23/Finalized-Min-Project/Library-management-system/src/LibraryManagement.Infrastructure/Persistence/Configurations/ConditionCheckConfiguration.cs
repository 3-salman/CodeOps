using LibraryManagement.Domain.Loans.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public sealed class ConditionCheckConfiguration : IEntityTypeConfiguration<ConditionCheck>
{
    public void Configure(EntityTypeBuilder<ConditionCheck> builder)
    {
        builder.ToTable("ConditionChecks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LoanId).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Condition).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RecordedByUserId).IsRequired();
        builder.Property(x => x.RecordedAt).IsRequired();

        builder.HasIndex(x => new { x.LoanId, x.Type });

        builder.HasOne(x => x.Loan)
            .WithMany(l => l.ConditionChecks)
            .HasForeignKey(x => x.LoanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
