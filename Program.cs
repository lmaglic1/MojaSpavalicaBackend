namespace MojaSpavalica;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using MojaSpavalica.Application.Services;
using MojaSpavalica.Domain.Context;
using MojaSpavalica.Infrastructure.Extensions;
using Serilog;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog((context, config) => config
            .ReadFrom.Configuration(context.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console());

        builder.Services.ConfigureSettings(builder.Configuration);
        builder.Services.ConfigureDatabase(builder.Configuration);
        builder.Services.ConfigureApplicationServices();
        builder.Services.ConfigureControllers();
        builder.Services.ConfigureJwt(builder.Configuration);
        builder.Services.ConfigureCors(builder.Configuration);
        builder.Services.ConfigureRateLimiting();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.ConfigureSwagger();

        var app = builder.Build();

        app.ConfigureExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        else
        {
            app.UseHsts();
        }

        app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.All });
        app.UseHttpsRedirection();
        app.UseCors("CorsPolicy");
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapControllers();
        app.MapGet("/", () => "Moja spavalica API");

        // Migracije i početni admin pri pokretanju.
        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<AuthService>().SeedAdminAsync();
        }

        await app.RunAsync();
    }
}
