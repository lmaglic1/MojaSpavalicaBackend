namespace MojaSpavalica.Application.ConfigurationModels;

public class SmtpSettings
{
    public const string Section = "Smtp";

    // Ako je Host prazan, mailovi se samo loguju (korisno lokalno).
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "Moja spavalica";
}
