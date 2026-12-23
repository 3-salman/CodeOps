using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.Infrastructure.Identity;
using Microsoft.Extensions.Options;

namespace LibraryManagement.UnitTests.Infrastructure;

public sealed class JwtTokenGeneratorTests
{
    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public void GenerateToken_ShouldIncludeExpectedClaimsAndExpiry()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "LibraryManagement.Api",
            Audience = "LibraryManagement.Client",
            SigningKey = "unit-test-signing-key-at-least-32-characters-long!",
            AccessTokenMinutes = 45
        });

        var generator = new JwtTokenGenerator(options, new FixedClock());
        var userId = Guid.NewGuid();
        var issued = generator.GenerateToken(userId, "admin@library.local", "Admin User", ["Admin"]);

        Assert.False(string.IsNullOrWhiteSpace(issued.AccessToken));
        Assert.Equal(new DateTimeOffset(2026, 6, 1, 10, 45, 0, TimeSpan.Zero), issued.ExpiresAtUtc);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(issued.AccessToken);
        Assert.Equal("LibraryManagement.Api", jwt.Issuer);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == userId.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
    }
}
