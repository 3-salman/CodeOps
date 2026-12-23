using LibraryManagement.Infrastructure;

namespace LibraryManagement.UnitTests.Infrastructure;

public sealed class ConnectionStringTests
{
    [Fact]
    public void NormalizePostgreSqlConnectionString_ShouldKeepKeyValueFormat()
    {
        const string input = "Host=localhost;Port=5432;Database=lib_db;Username=postgres;Password=secret";
        var result = DependencyInjection.NormalizePostgreSqlConnectionString(input);
        Assert.Equal(input, result);
    }

    [Fact]
    public void NormalizePostgreSqlConnectionString_ShouldConvertPostgresUri()
    {
        const string input = "postgresql://myuser:p%40ss@db.example.com:5433/library_prod";
        var result = DependencyInjection.NormalizePostgreSqlConnectionString(input);
        Assert.Contains("Host=db.example.com", result);
        Assert.Contains("Port=5433", result);
        Assert.Contains("Database=library_prod", result);
        Assert.Contains("Username=myuser", result);
        Assert.Contains("Password=p@ss", result);
    }
}
