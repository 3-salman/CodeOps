using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.Application.Features.Identity.DTOs;
using LibraryManagement.Application.Features.Loans.DTOs;
using LibraryManagement.Application.Features.Members.DTOs;
using LibraryManagement.Application.Features.Reporting.DTOs;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Fines.Enums;
using LibraryManagement.Domain.Members.Enums;
using LibraryManagement.IntegrationTests.Fixtures;

namespace LibraryManagement.IntegrationTests.Workflows;

[Collection(nameof(PostgreSqlCollection))]
public sealed class LibraryWorkflowIntegrationTests
{
    private readonly PostgreSqlApiFactory _factory;

    public LibraryWorkflowIntegrationTests(PostgreSqlApiFactory factory)
    {
        _factory = factory;
    }

    [PostgresFact]
    public async Task EndToEnd_CatalogCheckoutReturnPayCloseReceipt_ShouldSucceed()
    {
        var client = _factory.CreateClient();

        // Login as bootstrap admin
        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("admin@library.test", "Admin1234"));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var login = await loginResp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        // Create category, book, copy, member
        var catResp = await client.PostAsJsonAsync("/api/v1/categories", new CreateCategoryRequest("Engineering", "Software books"));
        Assert.Equal(HttpStatusCode.Created, catResp.StatusCode);
        var category = (await catResp.Content.ReadFromJsonAsync<CategoryResponse>())!;

        var bookResp = await client.PostAsJsonAsync("/api/v1/books", new CreateBookRequest(
            category.Id, "978-0-13-449416-6", "Clean Architecture", "Robert C. Martin",
            "Pearson", 2017, "English", BookFormat.Hardcover, 2000m, "E-101", "Architecture guide"));
        Assert.Equal(HttpStatusCode.Created, bookResp.StatusCode);
        var book = (await bookResp.Content.ReadFromJsonAsync<BookResponse>())!;

        var copyResp = await client.PostAsJsonAsync("/api/v1/copies", new CreateBookCopyRequest(
            book.Id, "INT-CA-001", CopyCondition.New, "Integration copy"));
        Assert.Equal(HttpStatusCode.Created, copyResp.StatusCode);
        var copy = (await copyResp.Content.ReadFromJsonAsync<BookCopyResponse>())!;

        var memberResp = await client.PostAsJsonAsync("/api/v1/members", new CreateMemberRequest(
            "INT-MEM-001", "Test Member", "+251911000222", "member@library.test",
            "Addis Ababa", MembershipTier.Standard, DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1))));
        Assert.Equal(HttpStatusCode.Created, memberResp.StatusCode);
        var member = (await memberResp.Content.ReadFromJsonAsync<MemberResponse>())!;

        // Checkout
        var checkoutResp = await client.PostAsJsonAsync("/api/v1/loans/checkout", new CheckoutLoanRequest(
            member.Id, copy.Id, CopyCondition.New, LoanDays: 14));
        Assert.Equal(HttpStatusCode.Created, checkoutResp.StatusCode);
        var loan = (await checkoutResp.Content.ReadFromJsonAsync<LoanDetailResponse>())!;

        // Duplicate checkout of the same copy must conflict (409)
        var dupResp = await client.PostAsJsonAsync("/api/v1/loans/checkout", new CheckoutLoanRequest(
            member.Id, copy.Id, CopyCondition.New, LoanDays: 14));
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Return with damage fee
        var returnResp = await client.PostAsJsonAsync($"/api/v1/loans/{loan.Id}/return", new ReturnLoanRequest(
            CopyCondition.Fair, DamageFee: 100m, Discount: 0m, Notes: "Minor wear"));
        Assert.Equal(HttpStatusCode.OK, returnResp.StatusCode);

        // Pay fine
        var payResp = await client.PostAsJsonAsync($"/api/v1/loans/{loan.Id}/payments", new RecordPaymentRequest(
            100m, PaymentMethod.Cash, "CASH-001", "Settled at desk"));
        Assert.Equal(HttpStatusCode.Created, payResp.StatusCode);

        // Close loan and issue receipt
        var closeResp = await client.PostAsync($"/api/v1/loans/{loan.Id}/close", null);
        Assert.Equal(HttpStatusCode.OK, closeResp.StatusCode);

        var receiptResp = await client.PostAsync($"/api/v1/loans/{loan.Id}/receipt", null);
        Assert.Equal(HttpStatusCode.Created, receiptResp.StatusCode);
        var receipt = (await receiptResp.Content.ReadFromJsonAsync<ReceiptResponse>())!;
        Assert.Equal(100m, receipt.TotalAmount);

        // Verify summary report
        var summaryResp = await client.GetAsync("/api/v1/reports/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
        var summary = (await summaryResp.Content.ReadFromJsonAsync<SummaryReportResponse>())!;
        Assert.True(summary.TotalBooks >= 1);
    }
}
