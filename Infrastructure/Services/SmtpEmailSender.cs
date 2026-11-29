namespace MojaSpavalica.Infrastructure.Services;

using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.Exceptions;

public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpSettings> settings, ILogger<SmtpEmailSender> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string htmlBody, string? replyTo = null)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host))
        {
            // Lokalni razvoj bez SMTP-a: mail se samo ispiše u log.
            _logger.LogWarning("SMTP nije podešen. Mail za {To} | {Subject}\n{Body}", toEmail, subject, htmlBody);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));

        if (!string.IsNullOrWhiteSpace(replyTo))
            message.ReplyTo.Add(MailboxAddress.Parse(replyTo));

        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.Auto);

            if (!string.IsNullOrWhiteSpace(_settings.Username))
                await client.AuthenticateAsync(_settings.Username, _settings.Password);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Slanje maila nije uspjelo. To: {To}, Subject: {Subject}", toEmail, subject);
            throw new ServiceUnavailableException("Slanje emaila trenutno nije moguće. Pokušajte ponovo kasnije.");
        }
    }
}
