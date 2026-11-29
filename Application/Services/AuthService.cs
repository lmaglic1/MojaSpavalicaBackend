namespace MojaSpavalica.Application.Services;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.DTOs;
using MojaSpavalica.Application.Exceptions;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Domain.Models;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly JwtSettings _jwt;
    private readonly AdminSeedSettings _seed;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordHasher<AdminUser> _hasher = new();

    public AuthService(
        AppDbContext db,
        IOptions<JwtSettings> jwt,
        IOptions<AdminSeedSettings> seed,
        ILogger<AuthService> logger)
    {
        _db = db;
        _jwt = jwt.Value;
        _seed = seed.Value;
        _logger = logger;
    }

    public async Task<TokenDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var admin = await _db.AdminUsers.SingleOrDefaultAsync(a => a.Email == email);

        var result = admin is null
            ? PasswordVerificationResult.Failed
            : _hasher.VerifyHashedPassword(admin, admin.PasswordHash, dto.Password);

        if (admin is null || result == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("Pogrešan email ili lozinka.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            admin.PasswordHash = _hasher.HashPassword(admin, dto.Password);
            await _db.SaveChangesAsync();
        }

        return CreateToken(admin);
    }

    // Pri prvom pokretanju pravi admina iz konfiguracije (AdminSeed sekcija).
    public async Task SeedAdminAsync()
    {
        if (await _db.AdminUsers.AnyAsync())
            return;

        if (string.IsNullOrWhiteSpace(_seed.Email) || string.IsNullOrWhiteSpace(_seed.Password))
        {
            _logger.LogWarning("U bazi nema admina, a AdminSeed:Email/Password nisu podešeni.");
            return;
        }

        var admin = new AdminUser
        {
            Id = Guid.CreateVersion7(),
            Email = _seed.Email.Trim().ToLowerInvariant(),
            CreatedAt = DateTime.UtcNow,
        };
        admin.PasswordHash = _hasher.HashPassword(admin, _seed.Password);

        _db.AdminUsers.Add(admin);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Kreiran početni admin {Email}.", admin.Email);
    }

    private TokenDto CreateToken(AdminUser admin)
    {
        var expiresAt = DateTime.UtcNow.AddHours(_jwt.ExpiresInHours);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SecretKey));

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, admin.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, admin.Email),
            ],
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new TokenDto(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
