namespace MojaSpavalica.Infrastructure.Extensions;

using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MojaSpavalica.Application.ConfigurationModels;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Infrastructure.BackgroundJobs;
using MojaSpavalica.Infrastructure.Services;

public static class ServiceExtensions
{
    public const string LoginRateLimit = "Login";
    public const string PublicFormRateLimit = "PublicForm";
    public const string DownloadRateLimit = "Download";

    public static void ConfigureSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.Section));
        services.Configure<SmtpSettings>(configuration.GetSection(SmtpSettings.Section));
        services.AddOptions<MonriSettings>()
            .Bind(configuration.GetSection(MonriSettings.Section))
            .Validate(settings => settings.HasValidConfiguration(), "Monri ključevi i HTTPS adresa frontenda su obavezni kad je plaćanje uključeno.")
            .ValidateOnStart();
        services.Configure<ShopSettings>(configuration.GetSection(ShopSettings.Section));
        services.Configure<AdminSeedSettings>(configuration.GetSection(AdminSeedSettings.Section));
    }

    public static void ConfigureDatabase(this IServiceCollection services, IConfiguration configuration)
        => services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("PostgresConnection")));

    public static void ConfigureApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<AuthService>();
        services.AddScoped<GuideService>();
        services.AddScoped<OrderService>();
        services.AddScoped<MonriService>();
        services.AddScoped<DownloadService>();
        services.AddScoped<AdminService>();
        services.AddHostedService<PendingOrderExpiryJob>();
    }

    public static void ConfigureControllers(this IServiceCollection services)
        => services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    public static void ConfigureJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtSettings.Section).Get<JwtSettings>() ?? new JwtSettings();

        if (jwt.SecretKey.Length < 32)
            throw new InvalidOperationException("Jwt:SecretKey mora imati najmanje 32 znaka.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                };
            });

        services.AddAuthorization();
    }

    public static void ConfigureCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options => options.AddPolicy("CorsPolicy", builder =>
            builder.WithOrigins(origins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .WithExposedHeaders("Content-Disposition")));
    }

    public static void ConfigureRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(LoginRateLimit, ctx => FixedWindowByIp(ctx, 10, TimeSpan.FromMinutes(5)));
            options.AddPolicy(PublicFormRateLimit, ctx => FixedWindowByIp(ctx, 10, TimeSpan.FromMinutes(10)));
            options.AddPolicy(DownloadRateLimit, ctx => FixedWindowByIp(ctx, 20, TimeSpan.FromMinutes(10)));
        });
    }

    public static void ConfigureSwagger(this IServiceCollection services)
        => services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Moja spavalica API", Version = "v1" });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Unesite JWT token dobijen sa /api/auth/login.",
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
            });
        });

    private static RateLimitPartition<string> FixedWindowByIp(HttpContext context, int permitLimit, TimeSpan window)
        => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = window, QueueLimit = 0 });
}
