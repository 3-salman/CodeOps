using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Domain.Loans.Enums;

namespace LibraryManagement.Domain.Fines.Entities;

public sealed class Receipt
{
    private Receipt()
    {
    }

    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public string Currency { get; private set; } = "ETB";
    public decimal LateFee { get; private set; }
    public decimal DamageOrLossFee { get; private set; }
    public decimal Discount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTimeOffset IssuedAt { get; private set; }

    public static Result<Receipt> IssueForLoan(Loan loan, string receiptNumber, DateTimeOffset issuedAt)
    {
        if (loan.Status != LoanStatus.Closed)
        {
            return Result.Failure<Receipt>(
                Error.Conflict("loan_not_closed", "A receipt can only be issued for a Closed loan."));
        }

        if (string.IsNullOrWhiteSpace(receiptNumber))
        {
            return Result.Failure<Receipt>(Error.Validation("receipt_number_required", "Receipt number is required."));
        }

        return Result.Success(new Receipt
        {
            Id = Guid.NewGuid(),
            LoanId = loan.Id,
            ReceiptNumber = receiptNumber.Trim().ToUpperInvariant(),
            Currency = loan.Currency,
            LateFee = loan.LateFee,
            DamageOrLossFee = loan.DamageOrLossFee,
            Discount = loan.Discount,
            TaxAmount = loan.TaxAmount,
            TotalAmount = loan.TotalFine,
            IssuedAt = issuedAt.ToUniversalTime()
        });
    }
}
