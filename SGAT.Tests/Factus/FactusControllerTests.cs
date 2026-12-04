using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.Controllers;

namespace SGAT.Tests.Factus;

public sealed class FactusControllerTests
{
    private readonly Mock<IFactusService> _factus = new(MockBehavior.Strict);
    private FacturasFactusController Documentos() => new(_factus.Object)
    {
        ControllerContext = new() { HttpContext = new DefaultHttpContext() }
    };

    private static JsonObject Nota(bool credito = true) => JsonNode.Parse("""
        {"reference_code":"REF","correction_concept_code":"1","bill_number":"SETP1",
         "customer":{"identification_document_code":"13","identification":"123","legal_organization_code":"2"},
         "payment_details":[{"payment_form":"1","payment_method_code":"10","amount":"100.00"}],
         "items":[{"note":"Corrección","code_reference":"P1","name":"Servicio","quantity":"1","price":"100.00",
          "unit_measure_code":"94","standard_code":"999","taxes":[{"code":"01","rate":"0.00"}]}]}
        """)!.AsObject();

    private static RespuestaFactusDto Respuesta() => new(202, HttpSimulado.Elemento("""{"message":"aceptado"}"""));

    [Theory]
    [InlineData("VerEmpresaAsync")]
    [InlineData("VerPorNumeroAsync")]
    [InlineData("VerNotaCreditoPorNumeroAsync")]
    [InlineData("VerNotaDebitoPorNumeroAsync")]
    [InlineData("DescargarPdfAsync")]
    [InlineData("DescargarPdfNotaCreditoAsync")]
    [InlineData("DescargarPdfNotaDebitoAsync")]
    [InlineData("EnviarCorreoAsync")]
    [InlineData("EnviarCorreoNotaCreditoAsync")]
    [InlineData("EnviarCorreoNotaDebitoAsync")]
    [InlineData("ListarNotasCreditoAsync")]
    [InlineData("ListarNotasDebitoAsync")]
    [InlineData("EliminarNoValidadaAsync")]
    [InlineData("EliminarNotaCreditoNoValidadaAsync")]
    [InlineData("EliminarNotaDebitoNoValidadaAsync")]
    public async Task OperacionesPropaganErroresRemotos(string nombre)
    {
        var servicio = new Mock<IFactusService>();
        servicio.SetReturnsDefault(Task.FromResult(new RespuestaFactusDto(422, HttpSimulado.Elemento("""{"message":"rechazado"}"""))));
        var controller = new FacturasFactusController(servicio.Object)
        {
            ControllerContext = new() { HttpContext = new DefaultHttpContext() }
        };
        var metodo = typeof(FacturasFactusController).GetMethod(nombre)!;
        var argumentos = metodo.GetParameters().Select(p => p.ParameterType == typeof(string) ? (object)"REF" :
            p.ParameterType == typeof(CancellationToken) ? CancellationToken.None :
            p.ParameterType == typeof(EnviarCorreoFactusDto) ? new EnviarCorreoFactusDto("a@example.com") :
            p.ParameterType == typeof(EnviarCorreoNotaCreditoFactusDto) ? new EnviarCorreoNotaCreditoFactusDto("a@example.com", null) :
            (object)new EnviarCorreoNotaDebitoFactusDto("a@example.com", null)).ToArray();
        var resultado = Assert.IsType<ObjectResult>(await (Task<IActionResult>)metodo.Invoke(controller, argumentos)!);
        Assert.Equal(422, resultado.StatusCode);
        Assert.Equal("rechazado", Assert.IsType<JsonElement>(resultado.Value).GetProperty("message").GetString());
        Assert.Equal(nombre, Assert.Single(servicio.Invocations).Method.Name);
    }

    [Theory]
    [InlineData("..", false, 400)]
    [InlineData("REF", false, 400)]
    [InlineData("REF", true, 202)]
    public async Task ReemplazoValidaReferenciaYNota(string referencia, bool completa, int codigo)
    {
        _factus.Setup(f => f.ReemplazarNotaCreditoPendienteAsync("REF", It.IsAny<JsonElement>(), default)).ReturnsAsync(Respuesta());
        var resultado = await Documentos().ReemplazarNotaCreditoPendienteAsync(referencia,
            completa ? JsonSerializer.SerializeToElement(Nota()) : HttpSimulado.Elemento("{}"), default);
        Assert.Equal(codigo, Assert.IsAssignableFrom<ObjectResult>(resultado).StatusCode);
    }

    [Theory]
    [InlineData(300, 202)]
    [InlineData(301, 400)]
    [InlineData(0, 400)]
    public async Task LogoJpegValidaDimensiones(int ancho, int codigo)
    {
        byte[] bytes = [255, 216, 255, 192, 0, 8, 8, 0, 100, (byte)(ancho >> 8), (byte)ancho, 0];
        using var stream = new MemoryStream(bytes);
        var imagen = new FormFile(stream, 0, bytes.Length, "image", "logo.jpg");
        _factus.Setup(f => f.ActualizarLogoEmpresaAsync(It.IsAny<Stream>(), "logo.jpg", "image/jpeg", default)).ReturnsAsync(Respuesta());
        var resultado = await new EmpresasFactusController(_factus.Object).ActualizarLogoAsync(imagen, default);
        Assert.Equal(codigo, Assert.IsAssignableFrom<ObjectResult>(resultado).StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{"reference_code":3}""")]
    [InlineData("""{"reference_code":" "}""")]
    public async Task FacturaSinReferenciaNoLlamaServicio(string json)
    {
        Assert.IsType<BadRequestObjectResult>(await Documentos().CrearYValidarAsync(HttpSimulado.Elemento(json), default));
        _factus.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FacturaValidaPropagaRespuestaYCancelacion()
    {
        using var cts = new CancellationTokenSource();
        _factus.Setup(f => f.CrearYValidarAsync(It.IsAny<JsonElement>(), cts.Token)).ReturnsAsync(Respuesta());
        var resultado = Assert.IsType<ObjectResult>(await Documentos().CrearYValidarAsync(
            HttpSimulado.Elemento("""{"reference_code":"REF"}"""), cts.Token));
        Assert.Equal(202, resultado.StatusCode);
        Assert.Equal("aceptado", Assert.IsType<JsonElement>(resultado.Value).GetProperty("message").GetString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NotaCompletaSeEnvia(bool credito)
    {
        var json = JsonSerializer.SerializeToElement(Nota());
        _factus.Setup(f => f.CrearNotaCreditoAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>())).ReturnsAsync(Respuesta());
        _factus.Setup(f => f.CrearNotaDebitoAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>())).ReturnsAsync(Respuesta());
        var controlador = Documentos();
        var resultado = credito ? await controlador.CrearNotaCreditoAsync(json, default) : await controlador.CrearNotaDebitoAsync(json, default);
        Assert.Equal(202, Assert.IsType<ObjectResult>(resultado).StatusCode);
    }

    [Theory]
    [InlineData("reference_code")]
    [InlineData("correction_concept_code")]
    [InlineData("bill_number")]
    [InlineData("payment_details")]
    [InlineData("items")]
    public async Task NotaSinCampoRequeridoSeRechaza(string campo)
    {
        var nota = Nota();
        nota.Remove(campo);
        var json = JsonSerializer.SerializeToElement(nota);
        Assert.IsType<BadRequestObjectResult>(await Documentos().CrearNotaCreditoAsync(json, default));
        Assert.IsType<BadRequestObjectResult>(await Documentos().CrearNotaDebitoAsync(json, default));
        _factus.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("payment_details", "[null]")]
    [InlineData("payment_details", "[1]")]
    [InlineData("items", "[null]")]
    [InlineData("items", "[\"invalido\"]")]
    [InlineData("items", "[]")]
    public async Task ArreglosMalformadosDevuelven400(string campo, string valor)
    {
        var nota = Nota();
        nota[campo] = JsonNode.Parse(valor);
        var json = JsonSerializer.SerializeToElement(nota);
        Assert.IsType<BadRequestObjectResult>(await Documentos().CrearNotaCreditoAsync(json, default));
        Assert.IsType<BadRequestObjectResult>(await Documentos().CrearNotaDebitoAsync(json, default));
        _factus.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task NotaSinReferenciaExigePeriodo(bool credito, bool periodo)
    {
        var nota = Nota();
        nota.Remove("bill_number");
        nota["customization_id"] = credito ? "22" : "32";
        if (periodo) nota["billing_period"] = JsonNode.Parse("""
            {"start_date":"2026-01-01","start_time":"00:00:00","end_date":"2026-01-31","end_time":"23:59:59"}
            """);
        _factus.Setup(f => f.CrearNotaCreditoAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>())).ReturnsAsync(Respuesta());
        _factus.Setup(f => f.CrearNotaDebitoAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>())).ReturnsAsync(Respuesta());
        var json = JsonSerializer.SerializeToElement(nota);
        var resultado = credito ? await Documentos().CrearNotaCreditoAsync(json, default) : await Documentos().CrearNotaDebitoAsync(json, default);
        Assert.Equal(periodo ? 202 : 400, Assert.IsAssignableFrom<ObjectResult>(resultado).StatusCode);
    }

    [Theory]
    [InlineData("factura")]
    [InlineData("credito")]
    [InlineData("debito")]
    public async Task EliminacionSinContenidoDevuelveSoloEstado(string documento)
    {
        _factus.Setup(f => f.EliminarNoValidadaAsync("REF", default)).ReturnsAsync(new RespuestaFactusDto(204, default));
        _factus.Setup(f => f.EliminarNotaCreditoNoValidadaAsync("REF", default)).ReturnsAsync(new RespuestaFactusDto(204, default));
        _factus.Setup(f => f.EliminarNotaDebitoNoValidadaAsync("REF", default)).ReturnsAsync(new RespuestaFactusDto(204, default));
        var controller = Documentos();
        var resultado = documento switch
        {
            "credito" => await controller.EliminarNotaCreditoNoValidadaAsync("REF", default),
            "debito" => await controller.EliminarNotaDebitoNoValidadaAsync("REF", default),
            _ => await controller.EliminarNoValidadaAsync("REF", default)
        };
        Assert.Equal(204, Assert.IsType<StatusCodeResult>(resultado).StatusCode);
    }

    [Fact]
    public async Task ListadoFiltraParametrosDesconocidos()
    {
        var controller = Documentos();
        controller.Request.QueryString = new("?page=2&filter%5Bnames%5D=Ana&desconocido=x");
        _factus.Setup(f => f.ListarAsync(It.Is<IReadOnlyDictionary<string, string?>>(d =>
            d.Count == 2 && d["page"] == "2" && d["filter[names]"] == "Ana"), default)).ReturnsAsync(Respuesta());
        Assert.Equal(202, Assert.IsType<ObjectResult>(await controller.ListarAsync(default)).StatusCode);
    }

    [Fact]
    public async Task ListadosRechazanParametrosDuplicados()
    {
        var controller = Documentos();
        controller.Request.QueryString = new("?page=1&page=2");
        Assert.IsType<BadRequestObjectResult>(await controller.ListarAsync(default));
        Assert.IsType<BadRequestObjectResult>(await controller.ListarNotasCreditoAsync(default));
        Assert.IsType<BadRequestObjectResult>(await controller.ListarNotasDebitoAsync(default));
        _factus.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("1", null, null, null, 400)]
    [InlineData("2", null, "Ana", null, 400)]
    [InlineData("3", null, null, null, 400)]
    [InlineData("1", "Taller", null, null, 202)]
    [InlineData("2", null, "Ana", "Pérez", 202)]
    public async Task EmpresaValidaTipoYDatos(string tipo, string? empresa, string? nombres, string? apellidos, int codigo)
    {
        _factus.Setup(f => f.ActualizarEmpresaAsync(It.IsAny<ActualizarEmpresaFactusDto>(), default)).ReturnsAsync(Respuesta());
        var dto = new ActualizarEmpresaFactusDto { CodigoOrganizacionLegal = tipo, Empresa = empresa, Nombres = nombres, Apellidos = apellidos };
        var resultado = await new EmpresasFactusController(_factus.Object).ActualizarAsync(dto, default);
        Assert.Equal(codigo, Assert.IsAssignableFrom<ObjectResult>(resultado).StatusCode);
        _factus.Verify(f => f.ActualizarEmpresaAsync(It.IsAny<ActualizarEmpresaFactusDto>(), default), codigo == 202 ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData("logo.png", 300, 202)]
    [InlineData("logo.png", 301, 400)]
    [InlineData("logo.png", 0, 400)]
    [InlineData("logo.exe", 100, 400)]
    public async Task LogoValidaExtensionYDimensiones(string nombre, int ancho, int codigo)
    {
        byte[] bytes = new byte[24];
        new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }.CopyTo(bytes, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), ancho);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), 100);
        using var stream = new MemoryStream(bytes);
        var imagen = new FormFile(stream, 0, bytes.Length, "image", nombre);
        _factus.Setup(f => f.ActualizarLogoEmpresaAsync(It.IsAny<Stream>(), nombre, "image/png", default)).ReturnsAsync(Respuesta());
        var resultado = await new EmpresasFactusController(_factus.Object).ActualizarLogoAsync(imagen, default);
        Assert.Equal(codigo, Assert.IsAssignableFrom<ObjectResult>(resultado).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(204800)]
    public async Task LogoVacioOExcesivoSeRechaza(int longitud)
    {
        using var stream = new MemoryStream(new byte[longitud]);
        var controller = new EmpresasFactusController(_factus.Object);
        Assert.IsType<BadRequestObjectResult>(await controller.ActualizarLogoAsync(new FormFile(stream, 0, longitud, "image", "a.png"), default));
        Assert.IsType<BadRequestObjectResult>(await controller.ActualizarLogoAsync(null, default));
        _factus.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AuthPropagaRespuesta(bool renovar)
    {
        var auth = new Mock<IFactusAuthService>();
        auth.Setup(a => a.ObtenerTokenAsync(default)).ReturnsAsync(Respuesta());
        auth.Setup(a => a.RenovarTokenAsync(It.IsAny<RenovarTokenFactusDto>(), default)).ReturnsAsync(Respuesta());
        var controller = new FactusAuthController(auth.Object);
        var resultado = renovar ? await controller.RenovarTokenAsync(new("r"), default) : await controller.ObtenerTokenAsync(default);
        Assert.Equal(202, Assert.IsType<ObjectResult>(resultado).StatusCode);
    }

    [Theory]
    [InlineData(typeof(FacturasFactusController))]
    [InlineData(typeof(EmpresasFactusController))]
    [InlineData(typeof(FactusAuthController))]
    public void RutasExigenRolesAdministrativos(Type tipo)
    {
        Assert.Equal("Administrador,Gerente", tipo.GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        Assert.DoesNotContain(tipo.GetMethods(), m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
    }

    [Fact]
    public void TokensNoSeAlmacenanEnCacheHttp()
    {
        foreach (var nombre in new[] { "ObtenerTokenAsync", "RenovarTokenAsync" })
        {
            var atributo = typeof(FactusAuthController).GetMethod(nombre)!.GetCustomAttribute<ResponseCacheAttribute>()!;
            Assert.True(atributo.NoStore);
            Assert.Equal(ResponseCacheLocation.None, atributo.Location);
        }
    }
}
