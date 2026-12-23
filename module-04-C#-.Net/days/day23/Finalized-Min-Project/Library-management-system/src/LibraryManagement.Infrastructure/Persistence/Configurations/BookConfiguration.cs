using LibraryManagement.Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books", t =>
            t.HasCheckConstraint("CK_Books_ReplacementCost_Positive", "\"ReplacementCost\" > 0"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CategoryId).IsRequired();
        builder.Property(x => x.Isbn).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Author).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Publisher).HasMaxLength(150);
        builder.Property(x => x.PublishedYear).IsRequired();
        builder.Property(x => x.Language).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Format).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.ReplacementCost).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(x => x.ShelfLocation).HasMaxLength(60);
        builder.Property(x => x.Summary).HasMaxLength(1000);
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasIndex(x => x.Isbn).IsUnique();
        builder.HasIndex(x => new { x.CategoryId, x.Title });
        builder.HasIndex(x => x.Author);

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
