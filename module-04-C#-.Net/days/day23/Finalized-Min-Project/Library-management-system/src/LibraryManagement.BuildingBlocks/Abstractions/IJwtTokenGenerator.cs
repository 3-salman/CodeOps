namespace LibraryManagement.BuildingBlocks.Abstractions;

public sealed record IssuedJwtToken(string AccessToken, DateTimeOffset ExpiresAtUtc);

public interface IJwtTokenGenerator
{
    IssuedJwtToken GenerateToken(
        Guid userId,
        string email,
        string fullName,
        IReadOnlyCollection<string> roles);
}
