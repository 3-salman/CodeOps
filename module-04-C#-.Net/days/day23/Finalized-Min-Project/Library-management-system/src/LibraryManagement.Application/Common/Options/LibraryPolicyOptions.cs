namespace LibraryManagement.Application.Common.Options;

public sealed class LibraryPolicyOptions
{
    public const string SectionName = "LibraryPolicy";

    public string Currency { get; set; } = "ETB";
    public int DefaultLoanDays { get; set; } = 14;
    public int DefaultRenewalDays { get; set; } = 7;
    public int MaxRenewals { get; set; } = 2;
    public int MaxActiveLoansPerMember { get; set; } = 5;
    public int GracePeriodDays { get; set; } = 1;
    public decimal DailyLateFee { get; set; } = 15m;
    public decimal MaxLateFeeMultiplierOfReplacement { get; set; } = 1.0m;
    public decimal TaxRatePercent { get; set; } = 0m;
    public int PendingHoldExpiryHours { get; set; } = 168;
    public int HoldPickupExpiryHours { get; set; } = 48;
    public int HoldSweepIntervalMinutes { get; set; } = 5;
    public bool EnableAutoExpiryWorker { get; set; } = true;
}
