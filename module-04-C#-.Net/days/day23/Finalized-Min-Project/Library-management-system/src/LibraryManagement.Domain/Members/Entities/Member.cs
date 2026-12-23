using LibraryManagement.Domain.Members.Enums;

namespace LibraryManagement.Domain.Members.Entities;

public sealed class Member
{
    private Member()
    {
    }

    public Guid Id { get; private set; }
    public string CardNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public MembershipTier Tier { get; private set; }
    public MembershipStatus Status { get; private set; }
    public DateOnly MembershipExpiry { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static string NormalizeCardNumber(string cardNumber) =>
        cardNumber.Trim().ToUpperInvariant();

    public static Member Create(
        string cardNumber,
        string fullName,
        string phone,
        string email,
        string? address,
        MembershipTier tier,
        DateOnly membershipExpiry,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(cardNumber))
        {
            throw new ArgumentException("Card number is required.", nameof(cardNumber));
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Full name is required.", nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Phone is required.", nameof(phone));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        return new Member
        {
            Id = Guid.NewGuid(),
            CardNumber = NormalizeCardNumber(cardNumber),
            FullName = fullName.Trim(),
            Phone = phone.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            Address = NormalizeOptional(address),
            Tier = tier,
            Status = MembershipStatus.Active,
            MembershipExpiry = membershipExpiry,
            CreatedAt = createdAt.ToUniversalTime()
        };
    }

    public void Update(
        string fullName,
        string phone,
        string email,
        string? address,
        MembershipTier tier,
        DateOnly membershipExpiry)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Full name is required.", nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Phone is required.", nameof(phone));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        FullName = fullName.Trim();
        Phone = phone.Trim();
        Email = email.Trim().ToLowerInvariant();
        Address = NormalizeOptional(address);
        Tier = tier;
        MembershipExpiry = membershipExpiry;
    }

    public void SetStatus(MembershipStatus status) => Status = status;

    public bool CanBorrowOn(DateTimeOffset atUtc) =>
        Status == MembershipStatus.Active &&
        MembershipExpiry >= DateOnly.FromDateTime(atUtc.UtcDateTime);

    public int GetMaxActiveLoans(int defaultMaxLoans) =>
        Tier switch
        {
            MembershipTier.Faculty => Math.Max(defaultMaxLoans, 10),
            MembershipTier.Premium => Math.Max(defaultMaxLoans, 8),
            MembershipTier.Student => Math.Max(defaultMaxLoans, 5),
            _ => defaultMaxLoans
        };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
