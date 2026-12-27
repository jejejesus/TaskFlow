using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Services.Application.DTOs.Realtime;
using Services.Application.Interfaces.Services;

namespace Services.Api.Controllers;

[ApiController]
[Route("api/realtime")]
[Authorize]
public sealed class RealtimeController(
    IRealtimeStream stream,
    IHostApplicationLifetime lifetime,
    TimeProvider timeProvider
) : ControllerBase
{
    /// <summary>
    /// Mantiene abierta la respuesta y escribe en ella cada cambio que la persona puede ver.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ServerSentEventsResult<RealtimeEvent> Get(CancellationToken cancellationToken)
    {
        return TypedResults.ServerSentEvents(ReadAsync(
            Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value),
            GetTimeUntilExpiration(),
            cancellationToken));
    }

    private async IAsyncEnumerable<RealtimeEvent> ReadAsync(
        Guid userId,
        TimeSpan timeUntilExpiration,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // Sin esto, apagar la API esperaría a que cada persona cerrara la página.
        using var expiration = new CancellationTokenSource(timeUntilExpiration, timeProvider);
        using var end = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            expiration.Token,
            lifetime.ApplicationStopping);

        await foreach (var change in stream.ReadAsync(userId, end.Token))
        {
            yield return change;
        }
    }

    /// <summary>La conexión no puede durar más que el token que la abrió.</summary>
    private TimeSpan GetTimeUntilExpiration()
    {
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(long.Parse(
            User.FindFirst(JwtRegisteredClaimNames.Exp)!.Value,
            CultureInfo.InvariantCulture));
        var remaining = expiresAt - timeProvider.GetUtcNow();

        // Un temporizador no acepta plazos negativos ni de más de unos 49 días.
        return TimeSpan.FromSeconds(Math.Clamp(
            remaining.TotalSeconds,
            0,
            TimeSpan.FromDays(30).TotalSeconds));
    }
}
