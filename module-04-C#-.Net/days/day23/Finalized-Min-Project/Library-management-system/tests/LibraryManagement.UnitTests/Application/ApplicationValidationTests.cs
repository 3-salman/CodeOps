using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Catalog.Validators;
using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.Application.Features.Fines.Validators;
using LibraryManagement.Application.Features.Identity.DTOs;
using LibraryManagement.Application.Features.Identity.Validators;
using LibraryManagement.Application.Features.Loans.DTOs;
using LibraryManagement.Application.Features.Loans.Validators;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Fines.Enums;

namespace LibraryManagement.UnitTests.Application;

public sealed class ApplicationValidationTests
{
    [Fact]
    public void ValidateLogin_InvalidEmail_ShouldReturnFieldError()
    {
        var error = IdentityRequestValidator.ValidateLogin(new LoginRequest("not-an-email", ""));
        Assert.NotNull(error);
        Assert.NotNull(error!.FieldErrors);
        Assert.True(error.FieldErrors!.ContainsKey("email"));
        Assert.True(error.FieldErrors!.ContainsKey("password"));
    }

    [Fact]
    public void ValidateBook_InvalidIsbnAndCost_ShouldFail()
    {
        var error = CatalogRequestValidator.ValidateBook(
            Guid.Empty, "123", "", "", null, 1200, "", -10m, null, null, 2026);
        Assert.NotNull(error);
        Assert.True(error!.FieldErrors!.ContainsKey("isbn"));
        Assert.True(error.FieldErrors.ContainsKey("replacementCost"));
    }

    [Fact]
    public void ValidateCheckoutAndPayment_InvalidAmounts_ShouldFail()
    {
        var checkoutError = LoanRequestValidator.ValidateCheckout(new CheckoutLoanRequest(Guid.Empty, Guid.Empty, CopyCondition.Good, LoanDays: 0));
        Assert.NotNull(checkoutError);
        Assert.True(checkoutError!.FieldErrors!.ContainsKey("loanDays"));

        var paymentError = FineRequestValidator.ValidatePayment(new RecordPaymentRequest(0m, PaymentMethod.Cash));
        Assert.NotNull(paymentError);
        Assert.True(paymentError!.FieldErrors!.ContainsKey("amount"));
    }
}
