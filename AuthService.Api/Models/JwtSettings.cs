namespace AuthService.Api.Models;

public sealed class JwtSettings
{
    public string Key { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = 120;
    public int RefreshTokenDays { get; init; } = 30;
}

