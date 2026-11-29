namespace MojaSpavalica.Application.DTOs;

using System.ComponentModel.DataAnnotations;

// Upit se ne čuva u bazi, samo se šalje mailom adminu (i potvrda klijentu).
public record ConsultationRequestDto(
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(254)] string Email,
    [StringLength(30)] string? Phone,
    [Required, StringLength(3000, MinimumLength = 10)] string Message);
