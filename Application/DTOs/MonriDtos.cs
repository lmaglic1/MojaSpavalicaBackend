namespace MojaSpavalica.Application.DTOs;

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

public record MonriBillingDto(
    [Required, StringLength(100, MinimumLength = 3)] string Address,
    [Required, StringLength(30, MinimumLength = 3)] string City,
    [Required, StringLength(9, MinimumLength = 3)] string PostalCode,
    [Required, RegularExpression("^[A-Za-z]{2}$")] string Country,
    [Required, RegularExpression(@"^[+\d ()/\-]{3,30}$")] string Phone);

public record MonriFormDto(string Url, IReadOnlyDictionary<string, string> Fields);

public record MonriCallbackDto(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("order_number")] string OrderNumber,
    [property: JsonPropertyName("amount")] int Amount,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("response_code")] string ResponseCode,
    [property: JsonPropertyName("transaction_type")] string TransactionType);
