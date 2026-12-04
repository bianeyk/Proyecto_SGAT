using Moq;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.Services;

namespace SGAT.Tests.Factus;

public sealed class FactusServiceTests
{
    private readonly HttpSimulado _http = new();
    private readonly Mock<IFactusTokenProvider> _token = new();
    private readonly FactusService _servicio;

    public FactusServiceTests()
    {
        _token.Setup(t => t.ObtenerAccessTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token-prueba");
        _servicio = new(_http.CrearCliente(), _token.Object);
    }

    public static TheoryData<string, string, string> Rutas => new()
    {
        { "empresa", "GET", "/v2/companies" },
        { "actualizar", "PUT", "/v2/companies" },
        { "logo", "POST", "/v2/companies/logo" },
        { "crear", "POST", "/v2/bills/validate" },
        { "crear-credito", "POST", "/v2/credit-notes/validate" },
        { "crear-debito", "POST", "/v2/debit-notes/validate" },
        { "listar", "GET", "/v2/bills" },
        { "listar-credito", "GET", "/v2/credit-notes" },
        { "listar-debito", "GET", "/v2/debit-notes" },
        { "ver", "GET", "/v2/bills/REF%20%26%201" },
        { "ver-credito", "GET", "/v2/credit-notes/REF%20%26%201" },
        { "ver-debito", "GET", "/v2/debit-notes/REF%20%26%201" },
        { "pdf", "GET", "/v2/bills/REF%20%26%201/download-pdf" },
        { "pdf-credito", "GET", "/v2/credit-notes/REF%20%26%201/download-pdf" },
        { "pdf-debito", "GET", "/v2/debit-notes/REF%20%26%201/download-pdf" },
        { "correo", "POST", "/v2/bills/REF%20%26%201/send-email" },
        { "correo-credito", "POST", "/v2/credit-notes/REF%20%26%201/send-email" },
        { "correo-debito", "POST", "/v2/debit-notes/REF%20%26%201/send-email" },
        { "eliminar", "DELETE", "/v2/bills/destroy/reference/REF%20%26%201" },
        { "eliminar-credito", "DELETE", "/v2/credit-notes/reference/REF%20%26%201" },
        { "eliminar-debito", "DELETE", "/v2/debit-notes/reference/REF%20%26%201" }
    };

    private Task<RespuestaFactusDto> Ejecutar(string operacion, string numero = "REF & 1") => operacion switch
    {
        "empresa" => _servicio.VerEmpresaAsync(default),
        "actualizar" => _servicio.ActualizarEmpresaAsync(new() { CodigoOrganizacionLegal = "1", Empresa = "Taller" }, default),
        "logo" => _servicio.ActualizarLogoEmpresaAsync(new MemoryStream([1, 2, 3]), "logo.png", "image/png", default),
        "crear" => _servicio.CrearYValidarAsync(HttpSimulado.Elemento("""{"reference_code":"REF"}"""), default),
        "crear-credito" => _servicio.CrearNotaCreditoAsync(HttpSimulado.Elemento("""{"reference_code":"REF"}"""), default),
        "crear-debito" => _servicio.CrearNotaDebitoAsync(HttpSimulado.Elemento("""{"reference_code":"REF"}"""), default),
        "listar" => _servicio.ListarAsync(new Dictionary<string, string?>(), default),
        "listar-credito" => _servicio.ListarNotasCreditoAsync(new Dictionary<string, string?>(), default),
        "listar-debito" => _servicio.ListarNotasDebitoAsync(new Dictionary<string, string?>(), default),
        "ver" => _servicio.VerPorNumeroAsync(numero, default),
        "ver-credito" => _servicio.VerNotaCreditoPorNumeroAsync(numero, default),
        "ver-debito" => _servicio.VerNotaDebitoPorNumeroAsync(numero, default),
        "pdf" => _servicio.DescargarPdfAsync(numero, default),
        "pdf-credito" => _servicio.DescargarPdfNotaCreditoAsync(numero, default),
        "pdf-debito" => _servicio.DescargarPdfNotaDebitoAsync(numero, default),
        "correo" => _servicio.EnviarCorreoAsync(numero, new("test@example.com"), default),
        "correo-credito" => _servicio.EnviarCorreoNotaCreditoAsync(numero, new("test@example.com", "AQID"), default),
        "correo-debito" => _servicio.EnviarCorreoNotaDebitoAsync(numero, new("test@example.com", "AQID"), default),
        "eliminar" => _servicio.EliminarNoValidadaAsync(numero, default),
        "eliminar-credito" => _servicio.EliminarNotaCreditoNoValidadaAsync(numero, default),
        "eliminar-debito" => _servicio.EliminarNotaDebitoNoValidadaAsync(numero, default),
        _ => throw new ArgumentOutOfRangeException(nameof(operacion))
    };

    [Theory]
    [MemberData(nameof(Rutas))]
    public async Task OperacionUsaContratoHttp(string operacion, string metodo, string ruta)
    {
        _http.Responder = (_, _) => Task.FromResult(HttpSimulado.Json(202, """{"message":"aceptado"}"""));
        var respuesta = await Ejecutar(operacion);
        Assert.Equal(202, respuesta.CodigoHttp);
        Assert.Equal("aceptado", respuesta.Contenido.GetProperty("message").GetString());
        var solicitud = Assert.Single(_http.Solicitudes);
        Assert.Equal((metodo, ruta, "Bearer token-prueba"), (solicitud.Metodo, solicitud.Ruta, solicitud.Token));
        if (operacion.StartsWith("crear")) Assert.Contains("\"reference_code\":\"REF\"", solicitud.Cuerpo);
        if (operacion == "actualizar") Assert.Contains("\"legal_organization_code\":\"1\"", solicitud.Cuerpo);
        if (operacion == "logo") Assert.Contains("image/png", solicitud.Cuerpo);
        if (operacion.StartsWith("correo")) Assert.Contains("\"email\":\"test@example.com\"", solicitud.Cuerpo);
        if (operacion is "correo-credito" or "correo-debito")
            Assert.Contains("\"pdf_base_64_encoded\":\"AQID\"", solicitud.Cuerpo);
    }

    public static IEnumerable<object[]> NumerosInvalidos =>
        from ruta in Rutas
        let operacion = (string)ruta[0]
        where operacion.StartsWith("ver") || operacion.StartsWith("pdf") ||
              operacion.StartsWith("correo") || operacion.StartsWith("eliminar")
        from valor in new[] { "", " ", ".", ".." }
        select new object[] { operacion, valor };

    [Theory]
    [MemberData(nameof(NumerosInvalidos))]
    public async Task NumeroInvalidoNoEnviaHttp(string operacion, string numero)
    {
        Assert.Equal(400, (await Ejecutar(operacion, numero)).CodigoHttp);
        Assert.Empty(_http.Solicitudes);
    }

    [Fact]
    public async Task FiltrosEscapadosNoInyectanParametros()
    {
        await _servicio.ListarAsync(new Dictionary<string, string?> { ["filter[names]"] = "A&B +", ["page"] = null }, default);
        Assert.Equal("/v2/bills?filter%5Bnames%5D=A%26B%20%2B&page=", Assert.Single(_http.Solicitudes).Ruta);
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    public async Task ReemplazoSinReferenciaNoElimina(string referencia)
    {
        Assert.Equal(400, (await _servicio.ReemplazarNotaCreditoPendienteAsync(referencia, HttpSimulado.Elemento("{}"), default)).CodigoHttp);
        Assert.Empty(_http.Solicitudes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PdfBase64InvalidoNoSeEnvia(bool credito)
    {
        var respuesta = credito
            ? await _servicio.EnviarCorreoNotaCreditoAsync("NC1", new("a@example.com", "%%%"), default)
            : await _servicio.EnviarCorreoNotaDebitoAsync("ND1", new("a@example.com", "%%%"), default);
        Assert.Equal(400, respuesta.CodigoHttp);
        Assert.Empty(_http.Solicitudes);
    }

    [Theory]
    [InlineData(204, 2)]
    [InlineData(422, 1)]
    public async Task ReemplazoSoloCreaTrasEliminarConExito(int codigo, int llamadas)
    {
        _http.Responder = (r, _) => Task.FromResult(r.Method == HttpMethod.Delete
            ? HttpSimulado.Json(codigo, codigo == 204 ? "" : "{}") : HttpSimulado.Json(201, "{}"));
        var respuesta = await _servicio.ReemplazarNotaCreditoPendienteAsync("NC1", HttpSimulado.Elemento("{}"), default);
        Assert.Equal(llamadas, _http.Solicitudes.Count);
        Assert.Equal(codigo == 204 ? 201 : 422, respuesta.CodigoHttp);
    }

    [Theory]
    [InlineData("eliminar")]
    [InlineData("eliminar-credito")]
    [InlineData("eliminar-debito")]
    public async Task EliminacionEsperaTokenAntesDeDisponerSolicitud(string operacion)
    {
        var espera = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        _token.Setup(t => t.ObtenerAccessTokenAsync(It.IsAny<CancellationToken>())).Returns(espera.Task);
        _http.Responder = (_, _) => Task.FromResult(HttpSimulado.Json(204, ""));
        var pendiente = Ejecutar(operacion);
        espera.SetResult("token");
        var respuesta = await pendiente;
        Assert.Equal(204, respuesta.CodigoHttp);
        Assert.Equal(System.Text.Json.JsonValueKind.Undefined, respuesta.Contenido.ValueKind);
    }

    [Theory]
    [InlineData("json", 502)]
    [InlineData("red", 502)]
    [InlineData("timeout", 504)]
    [InlineData("token", 503)]
    public async Task FallosSeTraducen(string fallo, int codigo)
    {
        if (fallo == "token")
            _token.Setup(t => t.ObtenerAccessTokenAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        _http.Responder = (_, _) => fallo switch
        {
            "red" => throw new HttpRequestException(),
            "timeout" => throw new TaskCanceledException(),
            _ => Task.FromResult(HttpSimulado.Json(200, "no-json"))
        };
        Assert.Equal(codigo, (await _servicio.VerEmpresaAsync(default)).CodigoHttp);
    }

    [Fact]
    public async Task CancelacionNoSeConvierteEnTimeout()
    {
        using var cts = new CancellationTokenSource();
        _http.Responder = (_, token) => { cts.Cancel(); throw new OperationCanceledException(token); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _servicio.VerEmpresaAsync(cts.Token));
    }
}
