using LibraryManagement.Domain.Audit;
using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Fines.Entities;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Domain.Maintenance.Entities;
using LibraryManagement.Domain.Members.Entities;
using LibraryManagement.Domain.Reservations.Entities;
using LibraryManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence;

public sealed class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookCopy> BookCopies => Set<BookCopy>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<BookReservation> BookReservations => Set<BookReservation>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<ConditionCheck> ConditionChecks => Set<ConditionCheck>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<CopyRepairRecord> CopyRepairRecords => Set<CopyRepairRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
