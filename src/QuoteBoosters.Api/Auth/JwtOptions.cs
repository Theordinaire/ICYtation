namespace QuoteBoosters.Api.Auth;

/// <summary>Section "Jwt". La clé (Jwt:Key) vient des user-secrets, jamais de appsettings.json.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "QuoteBoosters";
    public string Audience { get; set; } = "QuoteBoosters";
    public int ExpirationMinutes { get; set; } = 60 * 24 * 7;
}
