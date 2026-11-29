namespace MojaSpavalica.Application.DTOs;

using System.ComponentModel.DataAnnotations;

public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record TokenDto(string AccessToken, DateTime ExpiresAt);
