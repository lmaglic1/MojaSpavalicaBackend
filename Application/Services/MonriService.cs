namespace MojaSpavalica.Application.Services;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Exceptions;
using MojaSpavalica.Domain.Enums;
using MojaSpavalica.Domain.Models;

public class MonriService
{
    private const string CallbackPrefix = "WP3-callback ";
    private readonly MonriSettings _settings;

    public MonriService(IOptions<MonriSettings> settings) => _settings = settings.Value;

    public MonriMode Mode => _settings.Mode;

    public bool IsEnabled => Mode != MonriMode.Disabled;

    public MonriFormDto CreateForm(Order order, OrderForCreationDto dto)
    {
        if (dto.Billing is null || dto.FullName.Trim().Length is < 3 or > 30 || dto.Email.Trim().Length > 100)
            throw new BadRequestException("Unesite podatke za kartično plaćanje. Ime mora imati 3–30, a email najviše 100 znakova.");

        if (order.AmountMinor < 100)
            throw new BadRequestException("Iznos za kartično plaćanje mora biti najmanje 1,00 KM.");

        if (dto.ExpectedAmountMinor != order.AmountMinor || dto.ExpectedCurrency != order.Currency)
            throw new BadRequestException("Cijena vodiča se promijenila. Osvježite stranicu i pokušajte ponovo.");

        var amount = order.AmountMinor.ToString(CultureInfo.InvariantCulture);
        var digest = SHA512.HashData(Encoding.UTF8.GetBytes(_settings.MerchantKey + order.OrderNumber + amount + order.Currency));
        var url = Mode == MonriMode.Test ? "https://ipgtest.monri.com/v2/form" : "https://ipg.monri.com/v2/form";
        var billing = dto.Billing;

        return new MonriFormDto(url, new Dictionary<string, string>
        {
            ["authenticity_token"] = _settings.AuthenticityToken,
            ["order_number"] = order.OrderNumber,
            ["order_info"] = $"Moja Spavalica - {order.OrderNumber}",
            ["amount"] = amount,
            ["currency"] = order.Currency,
            ["transaction_type"] = "purchase",
            ["language"] = "ba",
            ["installments_disabled"] = "true",
            ["digest"] = Convert.ToHexStringLower(digest),
            ["ch_full_name"] = dto.FullName.Trim(),
            ["ch_email"] = order.Customer.Email,
            ["ch_address"] = billing.Address.Trim(),
            ["ch_city"] = billing.City.Trim(),
            ["ch_zip"] = billing.PostalCode.Trim(),
            ["ch_country"] = billing.Country.ToUpperInvariant(),
            ["ch_phone"] = billing.Phone.Trim(),
            ["cancel_url_override"] = OrderPageUrl(order.OrderNumber) + "?payment=cancelled",
        });
    }

    public bool HasValidCallbackSignature(string authorization, byte[] body)
    {
        if (!authorization.StartsWith(CallbackPrefix, StringComparison.Ordinal)
            || authorization.Length != CallbackPrefix.Length + 128)
            return false;

        byte[] signature;
        try
        {
            signature = Convert.FromHexString(authorization[CallbackPrefix.Length..]);
        }
        catch (FormatException)
        {
            return false;
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
        hash.AppendData(Encoding.UTF8.GetBytes(_settings.MerchantKey));
        hash.AppendData(body);
        return CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), signature);
    }

    public string OrderPageUrl(string orderNumber)
        => $"{_settings.FrontendOrigin.TrimEnd('/')}/narudzba/{Uri.EscapeDataString(orderNumber)}";
}
