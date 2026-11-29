namespace MojaSpavalica.Application.Services;

using System.Globalization;
using System.Net;

// Jednostavni HTML mailovi. Sav korisnički unos prolazi kroz HtmlEncode.
public static class EmailTemplates
{
    public static (string Subject, string Body) DownloadLink(
        string fullName, string guideTitle, string orderNumber, string downloadUrl, DateTime expiresAt, int maxDownloads)
    {
        var subject = $"Vaš vodič: {guideTitle}";
        var body = Wrap($"""
            <p>Zdravo {E(fullName)},</p>
            <p>hvala na kupovini! Vaša narudžba <strong>{E(orderNumber)}</strong> je uspješno plaćena.</p>
            <p>Vodič <strong>{E(guideTitle)}</strong> možete preuzeti ovdje:</p>
            <p><a href="{E(downloadUrl)}">Preuzmi vodič (PDF)</a></p>
            <p>Link važi do {FormatDate(expiresAt)} i može se iskoristiti najviše {maxDownloads} puta.</p>
            <p>Lijep pozdrav,<br/>Moja spavalica</p>
            """);
        return (subject, body);
    }

    public static (string Subject, string Body) PurchaseNotificationForAdmin(
        string orderNumber, string guideTitle, string customerName, string customerEmail, int amountMinor, string currency)
    {
        var subject = $"Nova kupovina: {guideTitle} ({orderNumber})";
        var body = Wrap($"""
            <p>Nova uspješna kupovina.</p>
            <ul>
              <li>Narudžba: {E(orderNumber)}</li>
              <li>Vodič: {E(guideTitle)}</li>
              <li>Kupac: {E(customerName)} ({E(customerEmail)})</li>
              <li>Iznos: {FormatMoney(amountMinor, currency)}</li>
            </ul>
            """);
        return (subject, body);
    }

    public static (string Subject, string Body) ConsultationForAdmin(string fullName, string email, string? phone, string message)
    {
        var subject = $"Novi upit za konsultacije: {fullName}";
        var body = Wrap($"""
            <p>Stigao je novi upit za konsultacije.</p>
            <ul>
              <li>Ime: {E(fullName)}</li>
              <li>Email: {E(email)}</li>
              <li>Telefon: {E(phone ?? "-")}</li>
            </ul>
            <p style="white-space:pre-wrap">{E(message)}</p>
            <p>Odgovorom na ovaj mail odgovarate direktno klijentu.</p>
            """);
        return (subject, body);
    }

    public static (string Subject, string Body) ConsultationConfirmation(string fullName)
    {
        var subject = "Primili smo vaš upit za konsultacije";
        var body = Wrap($"""
            <p>Zdravo {E(fullName)},</p>
            <p>vaš upit za konsultacije je uspješno zaprimljen. Javit ćemo vam se u najkraćem roku radi dogovora termina.</p>
            <p>Lijep pozdrav,<br/>Moja spavalica</p>
            """);
        return (subject, body);
    }

    public static string FormatMoney(int amountMinor, string currency)
        => string.Format(CultureInfo.InvariantCulture, "{0:0.00} {1}", amountMinor / 100m, currency == "BAM" ? "KM" : currency);

    private static string FormatDate(DateTime utc) => utc.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) + " (UTC)";

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static string Wrap(string content)
        => $"<div style=\"font-family:Arial,sans-serif;font-size:15px;line-height:1.5;color:#333\">{content}</div>";
}
