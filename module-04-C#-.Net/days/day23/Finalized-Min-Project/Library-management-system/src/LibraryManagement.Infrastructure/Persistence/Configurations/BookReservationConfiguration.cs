using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Members.Entities;
using LibraryManagement.Domain.Reservations.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public sealed class BookReservationConfiguration : IEntityTypeConfiguration<BookReservation>
{
    public void Configure(EntityTypeBuilder<BookReservation> builder)
    {
        builder.ToTable("BookReservations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.MemberId).IsRequired();
        builder.Property(x => x.BookId).IsRequired();
        builder.Property(x => x.AssignedCopyId);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.RequestedAt).IsRequired();
        builder.Property(x => x.ReadyAt);
        builder.Property(x => x.PickupExpiresAt);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CancellationReason).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);

        builder.HasIndex(x => new { x.BookId, x.Status, x.RequestedAt });
        builder.HasIndex(x => new { x.MemberId, x.Status });

        // Prevent a member from holding multiple active reservations for the same book.
        builder.HasIndex(x => new { x.MemberId, x.BookId })
            .HasDatabaseName("UX_BookReservations_Active_Member_Book")
            .IsUnique()
            .HasFilter("\"Status\" IN ('Pending', 'ReadyForPickup')");

        // Prevent a single physical copy from being assigned to two ReadyForPickup reservations.
        builder.HasIndex(x => x.AssignedCopyId)
            .HasDatabaseName("UX_BookReservations_Ready_Copy")
            .IsUnique()
            .HasFilter("\"AssignedCopyId\" IS NOT NULL AND \"Status\" = 'ReadyForPickup'");

        builder.HasOne<Member>()
            .WithMany()
            .HasForeignKey(x => x.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Book>()
            .WithMany()
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<BookCopy>()
            .WithMany()
            .HasForeignKey(x => x.AssignedCopyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
