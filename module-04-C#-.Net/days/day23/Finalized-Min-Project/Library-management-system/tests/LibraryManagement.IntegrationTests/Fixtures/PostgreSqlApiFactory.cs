using LibraryManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.IntegrationTests.Fixtures;

[CollectionDefinition(nameof(PostgreSqlCollection))]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlApiFactory>
{
}

public sealed class PostgreSqlApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string ConnectionEnvVar = "LIBRARY_TEST_CONNECTION";
    public const string TestJwtSigningKey = "integration-test-jwt-signing-key-32-chars-min!";

    public string? ConnectionString { get; } = Environment.GetEnvironmentVariable(ConnectionEnvVar);
    public bool IsDatabaseConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = ConnectionString ?? "Host=localhost;Port=5432;Database=library_management_test;Username=postgres;Password=placeholder",
            ["Jwt:Issuer"] = "LibraryManagement.Api",
            ["Jwt:Audience"] = "LibraryManagement.Client",
            ["Jwt:SigningKey"] = TestJwtSigningKey,
            ["Jwt:AccessTokenMinutes"] = "60",
            ["Database:SeedOnStartup"] = "false",
            ["Database:SeedDemoData"] = "false",
            ["RateLimiting:Enabled"] = "false",
            ["LibraryPolicy:EnableAutoExpiryWorker"] = "false",
            ["BootstrapAdmin:Email"] = "admin@library.test",
            ["BootstrapAdmin:Password"] = "Admin1234",
            ["BootstrapAdmin:FullName"] = "Integration Admin"
        };

        foreach (var kvp in settings)
        {
            builder.UseSetting(kvp.Key, kvp.Value);
        }
    }

    public async Task InitializeAsync()
    {
        if (!IsDatabaseConfigured)
        {
            return;
        }

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        await DatabaseSeeder.SeedAsync(Services, config);
    }

    public new Task DisposeAsync() => Task.CompletedTask;
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PostgreSqlApiFactory.ConnectionEnvVar)))
        {
            Skip = $"Set {PostgreSqlApiFactory.ConnectionEnvVar} to run PostgreSQL integration tests.";
        }
    }
}
