using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Infrastructure.Services;

public sealed class FactusAuthService(
    HttpClient cliente,
    IConfiguration configuracion,
    FactusTokenCache cache) : IFactusAuthService
{
    public async Task<RespuestaFactusDto> ObtenerTokenAsync(CancellationToken cancellationToken)
    {
        var parametros = ObtenerParametros();
        if (parametros.Values.Any(string.IsNullOrWhiteSpace))
            return Error(503, "Configura ClientId, ClientSecret, Username y Password de Factus.");

        return await SolicitarTokenAsync(parametros, cancellationToken);
    }

    public async Task<RespuestaFactusDto> RenovarTokenAsync(RenovarTokenFactusDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            return Error(400, "El refresh_token es obligatorio.");

        var parametros = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = configuracion["Factus:ClientId"] ?? "",
            ["client_secret"] = configuracion["Factus:ClientSecret"] ?? "",
            ["refresh_token"] = dto.RefreshToken
        };
        if (parametros.Values.Any(string.IsNullOrWhiteSpace))
            return Error(503, "Configura ClientId y ClientSecret de Factus.");

        return await SolicitarTokenAsync(parametros, cancellationToken);
    }

    private async Task<RespuestaFactusDto> SolicitarTokenAsync(Dictionary<string, string> parametros, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "oauth/token");
        solicitud.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        solicitud.Content = new FormUrlEncodedContent(parametros);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    private Dictionary<string, string> ObtenerParametros() => new()
    {
        ["grant_type"] = "password",
        ["client_id"] = configuracion["Factus:ClientId"] ?? "",
        ["client_secret"] = configuracion["Factus:ClientSecret"] ?? "",
        ["username"] = configuracion["Factus:Username"] ?? "",
        ["password"] = configuracion["Factus:Password"] ?? ""
    };

    private async Task<RespuestaFactusDto> EnviarAsync(HttpRequestMessage solicitud, CancellationToken cancellationToken)
    {
        try
        {
            using var respuesta = await cliente.SendAsync(solicitud, cancellationToken);
            if (!respuesta.IsSuccessStatusCode)
                return Error((int)respuesta.StatusCode, "No se pudo obtener el token de Factus.");

            var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            var token = ValidarRespuesta(contenido);
            if (token.CodigoHttp is >= 200 and < 300)
                GuardarToken(token.Contenido);
            return token;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Error(504, "Factus no respondió a tiempo.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return Error(502, "No se obtuvo una respuesta JSON válida de Factus.");
        }
    }

    private void GuardarToken(JsonElement contenido)
    {
        cache.Guardar(
            contenido.GetProperty("access_token").GetString()!,
            contenido.GetProperty("refresh_token").GetString()!,
            contenido.GetProperty("expires_in").GetInt32());
    }

    private static RespuestaFactusDto ValidarRespuesta(JsonElement contenido)
    {
        if (contenido.ValueKind != JsonValueKind.Object ||
            !contenido.TryGetProperty("access_token", out var acceso) ||
            !contenido.TryGetProperty("refresh_token", out var renovacion) ||
            acceso.ValueKind != JsonValueKind.String || renovacion.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(acceso.GetString()) || string.IsNullOrWhiteSpace(renovacion.GetString()))
            return Error(502, "Factus no devolvió los tokens esperados.");

        if (!contenido.TryGetProperty("expires_in", out var expiracion) ||
            expiracion.ValueKind != JsonValueKind.Number ||
            !expiracion.TryGetInt32(out var segundos) || segundos <= 0 ||
            !contenido.TryGetProperty("token_type", out var tipo) ||
            tipo.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(tipo.GetString()))
            return Error(502, "Factus no devolvió el tipo y la duración del token.");

        return new(200, JsonSerializer.SerializeToElement(new
        {
            access_token = acceso.GetString(), refresh_token = renovacion.GetString(),
            token_type = tipo.GetString(), expires_in = segundos
        }));
    }

    private static RespuestaFactusDto Error(int codigo, string mensaje) =>
        new(codigo, JsonSerializer.SerializeToElement(new { error = mensaje }));
}
