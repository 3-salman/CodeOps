using LibraryManagement.Application.Features.Loans.Interfaces;
using LibraryManagement.Infrastructure;
using LibraryManagement.IntegrationTests.Fixtures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.IntegrationTests.Startup;

public sealed class StartupValidationTests
{
    [Fact]
    public void AddInfrastructure_ShouldFailFast_WhenConnectionStringMissing()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            services.AddInfrastructure(configuration));

        Assert.Contains("DefaultConnection", ex.Message);
    }

    [Fact]
    public void ApiFactory_ShouldResolveServices_WhenConfiguredViaUseSetting()
    {
        using var factory = new PostgreSqlApiFactory();
        using var scope = factory.Services.CreateScope();

        var loanService = scope.ServiceProvider.GetRequiredService<ILoanService>();
        Assert.NotNull(loanService);
    }
}
