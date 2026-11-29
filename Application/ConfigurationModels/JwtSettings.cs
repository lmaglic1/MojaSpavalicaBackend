namespace MojaSpavalica.Application.ConfigurationModels;

public class JwtSettings
{
    public const string Section = "Jwt";

    public string SecretKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpiresInHours { get; set; } = 8;
}
