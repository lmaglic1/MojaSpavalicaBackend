namespace MojaSpavalica.Application.ConfigurationModels;

// Koristi se samo pri prvom pokretanju, dok u bazi nema nijednog admina.
public class AdminSeedSettings
{
    public const string Section = "AdminSeed";

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
