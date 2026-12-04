using Microsoft.Extensions.Configuration;
using SGAT.Application.DTOs.Factura;
using SGAT.Infrastructure.Services;

namespace SGAT.Tests.Factus;

public sealed class FactusAuthTests
{
    internal const string TokenJson = """{"access_token":"acceso","refresh_token":"renovacion","expires_in":3600,"token_type":"Bearer"}""";
    private readonly HttpSimulado _http = new();
    private readonly FactusTokenCache _cache = new();

    private FactusAuthService Crear(string? omitir = null)
    {
        var valores = new[] { "ClientId", "ClientSecret", "Username", "Password" }
            .Where(k => k != omitir).ToDictionary(k => $"Factus:{k}", _ => (string?)"prueba&+");
        return new(_http.CrearCliente(), new ConfigurationBuilder().AddInMemoryCollection(valores).Build(), _cache);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AutenticacionEnviaFormularioYGuardaTokens(bool renovar)
    {
        _http.Responder = (_, _) => Task.FromResult(HttpSimulado.Json(200, TokenJson));
        var servicio = Crear();
        var resultado = renovar ? await servicio.RenovarTokenAsync(new("anterior"), default)
            : await servicio.ObtenerTokenAsync(default);
        Assert.Equal(200, resultado.CodigoHttp);
        var solicitud = Assert.Single(_http.Solicitudes);
        Assert.Equal(("POST", "/oauth/token"), (solicitud.Metodo, solicitud.Ruta));
        Assert.Equal("application/x-www-form-urlencoded", solicitud.Tipo);
        Assert.Contains(renovar ? "grant_type=refresh_token" : "grant_type=password", solicitud.Cuerpo);
        Assert.Contains("client_secret=prueba%26%2B", solicitud.Cuerpo);
        Assert.Equal("acceso", _cache.Leer().AccessToken);
        Assert.Equal("renovacion", _cache.Leer().RefreshToken);
        Assert.InRange(_cache.Leer().ExpiraEn, DateTimeOffset.UtcNow.AddMinutes(59), DateTimeOffset.UtcNow.AddMinutes(61));
    }

    [Theory]
    [InlineData("ClientId")]
    [InlineData("ClientSecret")]
    [InlineData("Username")]
    [InlineData("Password")]
    public async Task CredencialesIncompletasNoHacenHttp(string campo)
    {
        Assert.Equal(503, (await Crear(campo).ObtenerTokenAsync(default)).CodigoHttp);
        Assert.Empty(_http.Solicitudes);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task RefreshVacioSeRechaza(string refresh)
    {
        Assert.Equal(400, (await Crear().RenovarTokenAsync(new(refresh), default)).CodigoHttp);
        Assert.Empty(_http.Solicitudes);
    }

    [Theory]
    [InlineData("ClientId")]
    [InlineData("ClientSecret")]
    public async Task RefreshRequiereCredencialesCliente(string campo)
    {
        Assert.Equal(503, (await Crear(campo).RenovarTokenAsync(new("refresh"), default)).CodigoHttp);
        Assert.Empty(_http.Solicitudes);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("no-json")]
    [InlineData("""{"access_token":1,"refresh_token":"r"}""")]
    [InlineData("""{"access_token":" ","refresh_token":"r"}""")]
    [InlineData("""{"access_token":"a","refresh_token":"r","expires_in":0,"token_type":"Bearer"}""")]
    [InlineData("""{"access_token":"a","refresh_token":"r","expires_in":3600,"token_type":""}""")]
    [InlineData("""{"access_token":"a","refresh_token":"r","expires_in":2147483648,"token_type":"Bearer"}""")]
    public async Task RespuestaInvalidaNoSobrescribeCache(string json)
    {
        _cache.Guardar("anterior", "refresh", 3600);
        _http.Responder = (_, _) => Task.FromResult(HttpSimulado.Json(200, json));
        Assert.Equal(502, (await Crear().ObtenerTokenAsync(default)).CodigoHttp);
        Assert.Equal("anterior", _cache.Leer().AccessToken);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(422)]
    [InlineData(500)]
    public async Task ErrorRemotoNoExponeRespuestaSensible(int codigo)
    {
        _http.Responder = (_, _) => Task.FromResult(HttpSimulado.Json(codigo, """{"secret":"sensible"}"""));
        var resultado = await Crear().ObtenerTokenAsync(default);
        Assert.Equal(codigo, resultado.CodigoHttp);
        Assert.DoesNotContain("sensible", resultado.Contenido.GetRawText());
    }

    [Theory]
    [InlineData(false, 502)]
    [InlineData(true, 504)]
    public async Task ErroresTransporteSeTraducen(bool timeout, int esperado)
    {
        _http.Responder = (_, _) => throw (timeout ? new TaskCanceledException() : new HttpRequestException());
        Assert.Equal(esperado, (await Crear().ObtenerTokenAsync(default)).CodigoHttp);
    }

    [Fact]
    public async Task CancelacionDelSolicitanteSePropaga()
    {
        using var cts = new CancellationTokenSource();
        _http.Responder = (_, token) => { cts.Cancel(); throw new OperationCanceledException(token); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Crear().ObtenerTokenAsync(cts.Token));
    }
}
