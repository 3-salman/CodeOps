using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Domain.Members.Entities;
using LibraryManagement.Domain.Reservations.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans", t =>
        {
            t.HasCheckConstraint("CK_Loans_ValidDueDate", "\"DueAt\" > \"CheckedOutAt\"");
            t.HasCheckConstraint("CK_Loans_Amounts_NonNegative",
                "\"ReplacementCostSnapshot\" > 0 AND \"LateFee\" >= 0 AND \"DamageOrLossFee\" >= 0 AND \"Discount\" >= 0 AND \"TaxAmount\" >= 0 AND \"TotalFine\" >= 0 AND \"RenewalCount\" >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LoanNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ReservationId);
        builder.Property(x => x.MemberId).IsRequired();
        builder.Property(x => x.BookCopyId).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.CheckedOutAt).IsRequired();
        builder.Property(x => x.DueAt).IsRequired();
        builder.Property(x => x.ReturnedAt);
        builder.Property(x => x.RenewalCount).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.ReplacementCostSnapshot).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.LateDaysCharged).IsRequired();
        builder.Property(x => x.LateFee).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.DamageOrLossFee).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.Discount).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.TaxAmount).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.TotalFine).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);

        builder.HasIndex(x => x.LoanNumber).IsUnique();
        builder.HasIndex(x => new { x.MemberId, x.Status });
        builder.HasIndex(x => new { x.Status, x.DueAt });

        // Database-level concurrency guard: a physical copy can only be on one active/open loan at a time.
        builder.HasIndex(x => x.BookCopyId)
            .HasDatabaseName("UX_Loans_Open_BookCopy")
            .IsUnique()
            .HasFilter("\"Status\" IN ('Active', 'Disputed')");

        builder.HasOne<Member>()
            .WithMany()
            .HasForeignKey(x => x.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<BookCopy>()
            .WithMany()
            .HasForeignKey(x => x.BookCopyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<BookReservation>()
            .WithMany()
            .HasForeignKey(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
