namespace MojaSpavalica.Infrastructure.Extensions;

using Microsoft.AspNetCore.Diagnostics;
using MojaSpavalica.Application.Exceptions;

public static class ExceptionMiddlewareExtensions
{
    public static void ConfigureExceptionHandler(this WebApplication app)
    {
        app.UseExceptionHandler(appError => appError.Run(async context =>
        {
            var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;

            var statusCode = error switch
            {
                BadRequestException or BadHttpRequestException => StatusCodes.Status400BadRequest,
                UnauthorizedException => StatusCodes.Status401Unauthorized,
                NotFoundException => StatusCodes.Status404NotFound,
                GoneException => StatusCodes.Status410Gone,
                ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError,
            };

            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Errors");
            if (statusCode == StatusCodes.Status500InternalServerError)
                logger.LogError(error, "Neočekivana greška na {Path}", context.Request.Path);
            else
                logger.LogInformation("{StatusCode} na {Path}: {Message}", statusCode, context.Request.Path, error?.Message);

            // Detalji neočekivanih grešaka se ne šalju klijentu.
            var message = statusCode == StatusCodes.Status500InternalServerError
                ? "Došlo je do greške na serveru."
                : error?.Message;

            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsJsonAsync(new { statusCode, message });
        }));
    }
}
