using System.Text.Json;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Infrastructure.Services;

internal sealed class FactusTokenProvider(
    IFactusAuthService autenticacion,
    FactusTokenCache cache) : IFactusTokenProvider
{
    private static readonly TimeSpan MargenRenovacion = TimeSpan.FromMinutes(2);

    public async Task<string> ObtenerAccessTokenAsync(CancellationToken cancellationToken)
    {
        var actual = cache.Leer();
        if (TokenVigente(actual.AccessToken, actual.ExpiraEn))
            return actual.AccessToken!;

        await cache.Renovacion.WaitAsync(cancellationToken);
        try
        {
            actual = cache.Leer();
            if (TokenVigente(actual.AccessToken, actual.ExpiraEn))
                return actual.AccessToken!;

            if (!string.IsNullOrWhiteSpace(actual.RefreshToken))
            {
                var renovado = await autenticacion.RenovarTokenAsync(
                    new RenovarTokenFactusDto(actual.RefreshToken), cancellationToken);
                if (EsExitoso(renovado))
                    return AccessTokenGuardado();
            }

            var nuevo = await autenticacion.ObtenerTokenAsync(cancellationToken);
            if (EsExitoso(nuevo))
                return AccessTokenGuardado();

            throw new InvalidOperationException(
                "No fue posible autenticar con Factus. Verifica las credenciales y el ambiente configurados.");
        }
        finally
        {
            cache.Renovacion.Release();
        }
    }

    private string AccessTokenGuardado()
    {
        var token = cache.Leer().AccessToken;
        return !string.IsNullOrWhiteSpace(token)
            ? token
            : throw new InvalidOperationException("Factus no retornó un token de acceso válido.");
    }

    private static bool TokenVigente(string? token, DateTimeOffset expiraEn) =>
        !string.IsNullOrWhiteSpace(token) && expiraEn > DateTimeOffset.UtcNow.Add(MargenRenovacion);

    private static bool EsExitoso(RespuestaFactusDto respuesta) =>
        respuesta.CodigoHttp is >= 200 and < 300 &&
        respuesta.Contenido.ValueKind == JsonValueKind.Object &&
        respuesta.Contenido.TryGetProperty("access_token", out var token) &&
        token.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(token.GetString());
}
