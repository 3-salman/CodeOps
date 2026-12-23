using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Fines.Entities;
using LibraryManagement.Domain.Fines.Enums;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Domain.Loans.Rules;
using LibraryManagement.Domain.Members.Entities;
using LibraryManagement.Domain.Members.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LibraryManagement.Infrastructure.Persistence;

/// <summary>
/// Idempotent demo dataset seeder; only executes when explicitly opted in via configuration.
/// </summary>
public static class DemoDataSeeder
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        bool allowDemoSeed,
        CancellationToken cancellationToken = default)
    {
        if (!allowDemoSeed)
        {
            throw new InvalidOperationException("Demo data seeding requires explicit opt-in via Database:SeedDemoData.");
        }

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");

        if (await dbContext.Books.AnyAsync(b => b.Isbn == "9780132350884", cancellationToken))
        {
            return;
        }

        var now = clock.UtcNow;

        // 1. Categories
        var fiction = await GetOrCreateCategoryAsync(dbContext, "Fiction", "Literary novels and classics", now, cancellationToken);
        var tech = await GetOrCreateCategoryAsync(dbContext, "Science & Technology", "Computer science, engineering, and natural sciences", now, cancellationToken);
        var history = await GetOrCreateCategoryAsync(dbContext, "History", "World and Ethiopian history", now, cancellationToken);
        var business = await GetOrCreateCategoryAsync(dbContext, "Business & Economics", "Management, finance, and entrepreneurship", now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // 2. Books
        var cleanCode = await GetOrCreateBookAsync(
            dbContext, tech.Id, "9780132350884", "Clean Code", "Robert C. Martin",
            "Prentice Hall", 2008, "English", BookFormat.Paperback, 1800m, "T-101",
            "A handbook of agile software craftsmanship.", now, cancellationToken);

        var pragmatic = await GetOrCreateBookAsync(
            dbContext, tech.Id, "9780135957059", "The Pragmatic Programmer", "David Thomas & Andrew Hunt",
            "Addison-Wesley", 2019, "English", BookFormat.Hardcover, 2100m, "T-102",
            "Classic guide to practical software engineering.", now, cancellationToken);

        var fikerEskeMekabir = await GetOrCreateBookAsync(
            dbContext, fiction.Id, "9789994400010", "Fiker Eske Mekabir", "Haddis Alemayehu",
            "Mega Publishing", 1968, "Amharic", BookFormat.Hardcover, 950m, "F-201",
            "Celebrated Ethiopian literary classic.", now, cancellationToken);

        var sapiens = await GetOrCreateBookAsync(
            dbContext, history.Id, "9780062316097", "Sapiens: A Brief History of Humankind", "Yuval Noah Harari",
            "Harper", 2015, "English", BookFormat.Paperback, 1450m, "H-301",
            "Survey of human history from the Stone Age to the present.", now, cancellationToken);

        var leanStartup = await GetOrCreateBookAsync(
            dbContext, business.Id, "9780307887894", "The Lean Startup", "Eric Ries",
            "Crown Business", 2011, "English", BookFormat.Paperback, 1300m, "B-401",
            "Validated learning and iterative product innovation.", now, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        // 3. Physical Copies
        var ccCopy1 = await GetOrCreateCopyAsync(dbContext, cleanCode.Id, "LIB-CC-001", CopyCondition.Good, "Main stack copy", now.AddMonths(-6), now, cancellationToken);
        await GetOrCreateCopyAsync(dbContext, cleanCode.Id, "LIB-CC-002", CopyCondition.New, "Backup copy", now.AddMonths(-2), now, cancellationToken);
        await GetOrCreateCopyAsync(dbContext, pragmatic.Id, "LIB-PP-001", CopyCondition.Good, null, now.AddMonths(-5), now, cancellationToken);
        await GetOrCreateCopyAsync(dbContext, fikerEskeMekabir.Id, "LIB-FEM-001", CopyCondition.Good, "Hardcover edition", now.AddMonths(-12), now, cancellationToken);
        await GetOrCreateCopyAsync(dbContext, fikerEskeMekabir.Id, "LIB-FEM-002", CopyCondition.Fair, "Reading room copy", now.AddMonths(-18), now, cancellationToken);
        await GetOrCreateCopyAsync(dbContext, sapiens.Id, "LIB-SAP-001", CopyCondition.New, null, now.AddMonths(-3), now, cancellationToken);
        await GetOrCreateCopyAsync(dbContext, leanStartup.Id, "LIB-LS-001", CopyCondition.Good, null, now.AddMonths(-4), now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // 4. Members
        var member1 = await GetOrCreateMemberAsync(dbContext, "MEM-1001", "Abebe Bikila", "+251911100200", "abebe.demo@library.local", "Bole Sub-City, Addis Ababa", MembershipTier.Standard, new DateOnly(2028, 12, 31), now, cancellationToken);
        await GetOrCreateMemberAsync(dbContext, "MEM-1002", "Sara Tadesse", "+251911300400", "sara.demo@library.local", "Yeka Sub-City, Addis Ababa", MembershipTier.Student, new DateOnly(2028, 6, 30), now, cancellationToken);
        await GetOrCreateMemberAsync(dbContext, "MEM-1003", "Dawit Mekonnen", "+251911500600", "dawit.demo@library.local", "Kirkos Sub-City, Addis Ababa", MembershipTier.Faculty, new DateOnly(2029, 9, 15), now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // 5. One completed & closed loan with a settled late fine + receipt
        if (!await dbContext.Loans.AnyAsync(l => l.LoanNumber == "LN-DEMO-0001", cancellationToken))
        {
            var actorId = await dbContext.Users
                .OrderBy(u => u.CreatedAt)
                .Select(u => u.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (actorId == Guid.Empty)
            {
                actorId = Guid.NewGuid();
            }

            var checkoutAt = now.AddDays(-20);
            var returnAt = now.AddDays(-2); // 4 days past a 14-day loan (3 chargeable after 1-day grace => 45 ETB)

            var (loan, checkoutCheck) = Loan.CreateCheckout(
                "LN-DEMO-0001",
                member1.Id,
                ccCopy1.Id,
                null,
                cleanCode.ReplacementCost,
                "ETB",
                14,
                CopyCondition.Good,
                "Demo checkout",
                actorId,
                checkoutAt);

            var returnCheck = loan.RecordReturn(
                CopyCondition.Good,
                "Returned intact",
                0m,
                0m,
                new FinePolicy(1, 15m, 1.0m, 0m),
                actorId,
                returnAt).Value;

            var payment = Payment.Create(
                loan.Id,
                loan.TotalFine,
                "ETB",
                PaymentMethod.MobileMoney,
                "DEMO-TELEBIRR-0001",
                PaymentStatus.Completed,
                returnAt,
                actorId,
                "Demo settled late fee");

            loan.Close(0m, returnAt);
            var receipt = Receipt.IssueForLoan(loan, "RCP-DEMO-0001", returnAt).Value;

            dbContext.Loans.Add(loan);
            dbContext.ConditionChecks.Add(checkoutCheck);
            dbContext.ConditionChecks.Add(returnCheck);
            dbContext.Payments.Add(payment);
            dbContext.Receipts.Add(receipt);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("Development demo library dataset seeded successfully.");
    }

    private static async Task<Category> GetOrCreateCategoryAsync(
        ApplicationDbContext db,
        string name,
        string description,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var existing = await db.Categories.FirstOrDefaultAsync(c => c.Name == name, ct);
        if (existing is not null)
        {
            return existing;
        }

        var category = Category.Create(name, description, now);
        db.Categories.Add(category);
        return category;
    }

    private static async Task<Book> GetOrCreateBookAsync(
        ApplicationDbContext db,
        Guid categoryId,
        string isbn,
        string title,
        string author,
        string publisher,
        int publishedYear,
        string language,
        BookFormat format,
        decimal replacementCost,
        string shelfLocation,
        string summary,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var normalized = Book.NormalizeIsbn(isbn);
        var existing = await db.Books.FirstOrDefaultAsync(b => b.Isbn == normalized, ct);
        if (existing is not null)
        {
            return existing;
        }

        var book = Book.Create(categoryId, normalized, title, author, publisher, publishedYear, language, format, replacementCost, shelfLocation, summary, now);
        db.Books.Add(book);
        return book;
    }

    private static async Task<BookCopy> GetOrCreateCopyAsync(
        ApplicationDbContext db,
        Guid bookId,
        string barcode,
        CopyCondition condition,
        string? notes,
        DateTimeOffset acquiredAt,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var normalized = BookCopy.NormalizeBarcode(barcode);
        var existing = await db.BookCopies.FirstOrDefaultAsync(c => c.Barcode == normalized, ct);
        if (existing is not null)
        {
            return existing;
        }

        var copy = BookCopy.Create(bookId, normalized, condition, notes, acquiredAt, now);
        db.BookCopies.Add(copy);
        return copy;
    }

    private static async Task<Member> GetOrCreateMemberAsync(
        ApplicationDbContext db,
        string cardNumber,
        string fullName,
        string phone,
        string email,
        string address,
        MembershipTier tier,
        DateOnly expiry,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var normalized = Member.NormalizeCardNumber(cardNumber);
        var existing = await db.Members.FirstOrDefaultAsync(m => m.CardNumber == normalized, ct);
        if (existing is not null)
        {
            return existing;
        }

        var member = Member.Create(normalized, fullName, phone, email, address, tier, expiry, now);
        db.Members.Add(member);
        return member;
    }
}
