using LibraryManagement.Application.Common.Options;
using LibraryManagement.Application.Features.Catalog.Interfaces;
using LibraryManagement.Application.Features.Fines.Interfaces;
using LibraryManagement.Application.Features.Identity.Interfaces;
using LibraryManagement.Application.Features.Loans.Interfaces;
using LibraryManagement.Application.Features.Maintenance.Interfaces;
using LibraryManagement.Application.Features.Members.Interfaces;
using LibraryManagement.Application.Features.Reporting.Interfaces;
using LibraryManagement.Application.Features.Reservations.Interfaces;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.Infrastructure.Audit;
using LibraryManagement.Infrastructure.Catalog;
using LibraryManagement.Infrastructure.Common;
using LibraryManagement.Infrastructure.Fines;
using LibraryManagement.Infrastructure.Identity;
using LibraryManagement.Infrastructure.Loans;
using LibraryManagement.Infrastructure.Maintenance;
using LibraryManagement.Infrastructure.Members;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Reporting;
using LibraryManagement.Infrastructure.Reservations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace LibraryManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rawConnectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            rawConnectionString = configuration["DATABASE_URL"];
        }

        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            if (EF.IsDesignTime)
            {
                rawConnectionString = "Host=localhost;Port=5432;Database=library_management_dev;Username=postgres;Password=design_time_only";
            }
            else
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection must be configured (use .NET User Secrets in development).");
            }
        }

        var connectionString = NormalizePostgreSqlConnectionString(rawConnectionString);

        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        services.Configure<JwtOptions>(options =>
        {
            options.Issuer = jwtSection["Issuer"] ?? string.Empty;
            options.Audience = jwtSection["Audience"] ?? string.Empty;
            options.SigningKey = jwtSection["SigningKey"] ?? string.Empty;
            if (int.TryParse(jwtSection["AccessTokenMinutes"], out var minutes) && minutes > 0)
            {
                options.AccessTokenMinutes = minutes;
            }
        });

        var policySection = configuration.GetSection(LibraryPolicyOptions.SectionName);
        services.Configure<LibraryPolicyOptions>(options =>
        {
            if (!string.IsNullOrWhiteSpace(policySection["Currency"]))
            {
                options.Currency = policySection["Currency"]!.Trim().ToUpperInvariant();
            }
            if (int.TryParse(policySection["DefaultLoanDays"], out var loanDays) && loanDays > 0)
            {
                options.DefaultLoanDays = loanDays;
            }
            if (int.TryParse(policySection["DefaultRenewalDays"], out var renewalDays) && renewalDays > 0)
            {
                options.DefaultRenewalDays = renewalDays;
            }
            if (int.TryParse(policySection["MaxRenewals"], out var maxRenewals) && maxRenewals >= 0)
            {
                options.MaxRenewals = maxRenewals;
            }
            if (int.TryParse(policySection["MaxActiveLoansPerMember"], out var maxActive) && maxActive > 0)
            {
                options.MaxActiveLoansPerMember = maxActive;
            }
            if (int.TryParse(policySection["GracePeriodDays"], out var grace) && grace >= 0)
            {
                options.GracePeriodDays = grace;
            }
            if (decimal.TryParse(policySection["DailyLateFee"], out var lateFee) && lateFee >= 0)
            {
                options.DailyLateFee = lateFee;
            }
            if (decimal.TryParse(policySection["MaxLateFeeMultiplierOfReplacement"], out var cap) && cap >= 0)
            {
                options.MaxLateFeeMultiplierOfReplacement = cap;
            }
            if (decimal.TryParse(policySection["TaxRatePercent"], out var tax) && tax >= 0)
            {
                options.TaxRatePercent = tax;
            }
            if (int.TryParse(policySection["PendingHoldExpiryHours"], out var pendingHours) && pendingHours > 0)
            {
                options.PendingHoldExpiryHours = pendingHours;
            }
            if (int.TryParse(policySection["HoldPickupExpiryHours"], out var pickupHours) && pickupHours > 0)
            {
                options.HoldPickupExpiryHours = pickupHours;
            }
            if (int.TryParse(policySection["HoldSweepIntervalMinutes"], out var sweepMinutes) && sweepMinutes > 0)
            {
                options.HoldSweepIntervalMinutes = sweepMinutes;
            }
            if (bool.TryParse(policySection["EnableAutoExpiryWorker"], out var enableWorker))
            {
                options.EnableAutoExpiryWorker = enableWorker;
            }
        });

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IBookCopyService, BookCopyService>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<IFineBillingService, FineBillingService>();
        services.AddScoped<ICopyRepairService, CopyRepairService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }

    /// <summary>
    /// Converts cloud-provider postgres:// or postgresql:// URIs into standard Npgsql key/value connection strings.
    /// </summary>
    public static string NormalizePostgreSqlConnectionString(string connectionString)
    {
        var trimmed = connectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = uri.AbsolutePath.Trim('/'),
            Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty,
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Prefer
        };

        return builder.ConnectionString;
    }
}
