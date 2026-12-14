using System.Text.Json;
using Moq;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services;
using SGAT.Domain.Entities;

namespace SGAT.Tests.Factus;

public sealed class FacturaElectronicaTests
{
    private readonly Mock<IFacturaRepository> _repo = new();
    private readonly Mock<IFactusService> _factus = new(MockBehavior.Strict);
    private readonly FacturaService _servicio;
    private readonly Cliente _cliente = new() { IdCliente = 1, Nombre = "Ana", NumDoc = "12345" };
    private Factura? _guardada;

    public FacturaElectronicaTests()
    {
        _servicio = new(_repo.Object, _factus.Object);
        _repo.Setup(r => r.GetClienteActivoAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(_cliente);
        _repo.Setup(r => r.GenerarNumeroFacturaAsync()).ReturnsAsync("FAC-000001");
        _repo.Setup(r => r.PersistirAsync(It.IsAny<Factura>(), It.IsAny<CancellationToken>()))
            .Callback<Factura, CancellationToken>((f, _) => _guardada = f).Returns(Task.CompletedTask);
    }

    private static CrearFacturaDto Datos(bool electronica = true) => new()
    {
        IdCliente = 1, MetodoPago = "EFECTIVO", FacturaElectronica = electronica, GarantiaDias = 90,
        CodigoMunicipioCliente = "11001", FechaVencimiento = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd"),
        Detalles = [new() { Tipo = "SERVICIO", Descripcion = "Reparación", Cantidad = 2,
            PrecioUnitario = 100, TarifaImpuesto = 19, CodigoUnidadMedida = "94",
            CodigoEstandar = "999", CodigoImpuesto = "01" }]
    };

    private static RespuestaFactusDto Respuesta(int codigo = 201) => new(codigo,
        HttpSimulado.Elemento("""{"data":{"number":"SETP1","cufe":"cufe-prueba","is_validated":true}}"""));

    private Factura Existente(string estado = "ERROR_504")
    {
        var factura = new Factura { IdFactura = 1, IdCliente = 1, Cliente = _cliente,
            NumeroFactura = "FAC-000001", ReferenciaFactus = "FAC-000001",
            FacturaElectronicaSolicitada = true, EstadoFacturaFactus = estado,
            SolicitudFactusJson = """{"reference_code":"FAC-000001"}""" };
        _repo.Setup(r => r.GetConDetallesAsync(1)).ReturnsAsync(factura);
        return factura;
    }

    [Fact]
    public async Task ElectronicaSinTarifaSeRechazaYNoSuponeIva()
    {
        var datos = Datos();
        datos.Detalles[0].TarifaImpuesto = null;
        var error = await Assert.ThrowsAsync<ArgumentException>(() => _servicio.CrearAsync(datos, "usuario"));
        Assert.Contains("IVA", error.Message);
    }

    [Theory]
    [InlineData(0, 200)]
    [InlineData(5, 210)]
    public async Task ElectronicaUsaLaTarifaElegida(int tarifa, int total)
    {
        _factus.Setup(f => f.CrearYValidarAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>())).ReturnsAsync(Respuesta());
        var datos = Datos();
        datos.Detalles[0].TarifaImpuesto = tarifa;
        Assert.Equal(total, (await _servicio.CrearAsync(datos, "usuario")).Total);
    }

    [Fact]
    public async Task VentaDirectaConSaldoExigeVencimiento()
    {
        var datos = Datos(false);
        datos.FechaVencimiento = null;
        var error = await Assert.ThrowsAsync<ArgumentException>(() => _servicio.CrearAsync(datos, "usuario"));
        Assert.Contains("saldo", error.Message);
    }

    [Fact]
    public async Task FacturaLocalNoEnviaFactusNiLiquidaIva()
    {
        var resultado = await _servicio.CrearAsync(Datos(false), "usuario");
        Assert.Equal(200m, resultado.Total);
        Assert.Equal(0m, resultado.ValorIva);
        Assert.Null(resultado.FacturaElectronicaEstado);
        Assert.Equal(1, _guardada!.IdCliente);
        _factus.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CrearElectronicaUsaClienteConsultadoYConservaRespuesta()
    {
        JsonElement solicitud = default;
        _factus.Setup(f => f.CrearYValidarAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>()))
            .Callback<JsonElement, CancellationToken>((json, _) => solicitud = json.Clone()).ReturnsAsync(Respuesta());
        var resultado = await _servicio.CrearAsync(Datos(), "usuario");
        Assert.Equal(238m, resultado.Total);
        Assert.Equal("VALIDADA", resultado.FacturaElectronicaEstado);
        Assert.Equal("SETP1", resultado.NumeroFacturaFactus);
        Assert.Equal("cufe-prueba", resultado.CufeFactus);
        Assert.Equal("12345", solicitud.GetProperty("customer").GetProperty("identification").GetString());
        Assert.Equal("238.00", solicitud.GetProperty("payment_details")[0].GetProperty("amount").GetString());
        Assert.Equal("19.00", solicitud.GetProperty("items")[0].GetProperty("taxes")[0].GetProperty("rate").GetString());
        Assert.Equal("FAC-000001", solicitud.GetProperty("reference_code").GetString());
        Assert.NotNull(_guardada!.SolicitudFactusJson);
    }

    [Theory]
    [InlineData(204, 2, "VALIDADA")]
    [InlineData(422, 1, "ERROR_409")]
    public async Task ReintentoResuelveConflictoSoloSiPuedeEliminar(int codigo, int envios, string estado)
    {
        var factura = Existente();
        _factus.SetupSequence(f => f.CrearYValidarAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Respuesta(409)).ReturnsAsync(Respuesta());
        _factus.Setup(f => f.EliminarNoValidadaAsync("FAC-000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaFactusDto(codigo, default));
        var resultado = await _servicio.ReintentarFacturaElectronicaAsync(1, default);
        Assert.Equal(estado, resultado.FacturaElectronicaEstado);
        Assert.Same(factura, _guardada);
        _factus.Verify(f => f.CrearYValidarAsync(It.IsAny<JsonElement>(), It.IsAny<CancellationToken>()), Times.Exactly(envios));
    }

    [Theory]
    [InlineData("editar")]
    [InlineData("anular")]
    [InlineData("eliminar")]
    [InlineData("reintentar")]
    public async Task ValidadaNoPermiteModificarDocumento(string accion)
    {
        Existente("VALIDADA");
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            switch (accion)
            {
                case "editar": await _servicio.ActualizarAsync(1, Datos(), "usuario"); break;
                case "anular": await _servicio.AnularAsync(1, "usuario"); break;
                case "eliminar": await _servicio.EliminarAsync(1, "usuario"); break;
                default: await _servicio.ReintentarFacturaElectronicaAsync(1, default); break;
            }
        });
        _factus.VerifyNoOtherCalls();
        Assert.Null(_guardada);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RechazoRemotoImpideAnularOEliminar(bool anular)
    {
        Existente();
        _factus.Setup(f => f.EliminarNoValidadaAsync("FAC-000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Respuesta(422));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            anular ? _servicio.AnularAsync(1, "u") : _servicio.EliminarAsync(1, "u"));
        _repo.Verify(r => r.Delete(It.IsAny<Factura>()), Times.Never);
        Assert.Null(_guardada);
    }

    [Theory]
    [InlineData(200, "{\"data\":{\"data\":[],\"pagination\":{\"total\":0}}}", true)]
    [InlineData(200, "{\"data\":{\"data\":[{}],\"pagination\":{\"total\":1}}}", false)]
    [InlineData(200, "{}", false)]
    [InlineData(500, "{\"data\":{\"pagination\":{\"total\":0}}}", false)]
    public async Task SoloSeAnulaSinEliminarSiFactusConfirmaQueNoExiste(int codigo, string lista, bool anula)
    {
        var factura = Existente();
        _factus.Setup(f => f.EliminarNoValidadaAsync("FAC-000001", default)).ReturnsAsync(new RespuestaFactusDto(404, default));
        _factus.Setup(f => f.ListarAsync(It.Is<IReadOnlyDictionary<string, string?>>(d =>
                d.Count == 1 && d["filter[reference_code]"] == "FAC-000001"), default))
            .ReturnsAsync(new RespuestaFactusDto(codigo, JsonDocument.Parse(lista).RootElement));
        if (anula) Assert.True(await _servicio.AnularAsync(1, "u"));
        else await Assert.ThrowsAsync<InvalidOperationException>(() => _servicio.AnularAsync(1, "u"));
        Assert.Equal(anula, factura.Estado.ToString() == "ANULADA");
    }

    [Fact]
    public async Task CreditoSinVencimientoSeRechazaAntesDePersistir()
    {
        var dto = Datos();
        dto.FormaPagoFactus = "2"; dto.FechaVencimiento = null;
        await Assert.ThrowsAsync<ArgumentException>(() => _servicio.CrearAsync(dto, "u"));
        Assert.Null(_guardada);
        _factus.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task EditarElectronicaUsaNuevoClienteEnSolicitud()
    {
        Existente().Cliente = new Cliente { IdCliente = 2, Nombre = "Anterior", NumDoc = "999" };
        _factus.Setup(f => f.EliminarNoValidadaAsync("FAC-000001", default)).ReturnsAsync(new RespuestaFactusDto(204, default));
        _factus.Setup(f => f.CrearYValidarAsync(It.Is<JsonElement>(j =>
            j.GetProperty("customer").GetProperty("identification").GetString() == "12345"), default)).ReturnsAsync(Respuesta());
        var resultado = await _servicio.ActualizarAsync(1, Datos(), "u");
        Assert.Equal("VALIDADA", resultado.FacturaElectronicaEstado);
        Assert.Equal(1, _guardada!.IdCliente);
    }

    [Theory]
    [InlineData(204, "VALIDADA")]
    [InlineData(422, "ERROR_409")]
    public async Task CreacionConConflictoConservaReferencia(int eliminacion, string esperado)
    {
        _factus.SetupSequence(f => f.CrearYValidarAsync(It.IsAny<JsonElement>(), default))
            .ReturnsAsync(Respuesta(409)).ReturnsAsync(Respuesta());
        _factus.Setup(f => f.EliminarNoValidadaAsync("FAC-000001", default))
            .ReturnsAsync(new RespuestaFactusDto(eliminacion, default));
        Assert.Equal(esperado, (await _servicio.CrearAsync(Datos(), "u")).FacturaElectronicaEstado);
        Assert.Equal("FAC-000001", _guardada!.ReferenciaFactus);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DocumentoPendienteSePuedeRetirar(bool anular)
    {
        var factura = Existente();
        _factus.Setup(f => f.EliminarNoValidadaAsync("FAC-000001", default)).ReturnsAsync(new RespuestaFactusDto(204, default));
        Assert.True(anular ? await _servicio.AnularAsync(1, "u") : await _servicio.EliminarAsync(1, "u"));
        if (anular) Assert.Equal("ANULADA", factura.Estado.ToString());
        else _repo.Verify(r => r.Delete(factura), Times.Once);
    }

    [Fact]
    public async Task ReintentoSinSolicitudSeRechaza()
    {
        Existente().SolicitudFactusJson = null;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _servicio.ReintentarFacturaElectronicaAsync(1, default));
        _factus.VerifyNoOtherCalls();
    }
}
