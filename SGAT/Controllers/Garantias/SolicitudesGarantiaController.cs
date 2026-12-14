using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.SGAT.Domain.Enums;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

public sealed class SolicitudesGarantiaController(ConsultaGarantiasService consulta, IGestionGarantiasService gestion,
    IGarantiasContexto contexto) : GarantiasControllerBase(contexto)
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index([FromQuery] FiltroSolicitudesViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var resultado = await consulta.SolicitudesAsync(new(null, filtro.Codigo, filtro.Cliente, filtro.IdFactura, filtro.Serial,
            filtro.Estado, filtro.IdTecnico, filtro.Desde, filtro.Hasta?.Date.AddDays(1), new(filtro.Pagina)), ct);
        return View(new ListadoSolicitudesViewModel(filtro, resultado, await consulta.TecnicosAsync(ct)));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var ficha = await consulta.SolicitudAsync(id, ct);
        if (ficha is null) return NotFound();
        var reemplazos = ficha.Solicitud is { IdLoteProducto: int lote, Resumen: { Decision: CoberturaGarantiaEnum.APROBADA, FechaEntrega: null } }
            ? await consulta.UnidadesParaReponerAsync(lote, ct, EstadoLoteProductoEnum.DISPONIBLE) : [];
        return View(new DetalleSolicitudViewModel(ficha, await consulta.TecnicosAsync(ct), reemplazos,
            ficha.Solicitud.IdLoteProducto is int cubierta ? await consulta.LoteAsync(cubierta, ct) : null, await consulta.SustitucionAsync(id, ct),
            await consulta.LineaPorReconocerAsync(ficha.Solicitud, ct)));
    }

    [HttpGet]
    public async Task<IActionResult> Comprobante(int id, CancellationToken ct)
    {
        var ficha = await consulta.SolicitudAsync(id, ct);
        return ficha is null ? NotFound() : View(ficha.Solicitud);
    }

    [HttpPost]
    public Task<IActionResult> Create([FromForm] RegistrarSolicitudGarantiaDto dto, CancellationToken ct)
        => GuardarAsync(async () => RedirectToAction(nameof(Details), new { id = await gestion.RegistrarSolicitudAsync(dto, ct) }),
            () => RedirectToAction("Details", "GarantiasClientes", new { id = dto.IdGarantiaCliente }));

    // Lo facturado que no tiene garantía registrada. El id es el de la factura.
    [HttpGet]
    public async Task<IActionResult> SinGarantia(int id, CancellationToken ct)
    {
        var lineas = await consulta.LineasFacturaAsync(id, ct);
        return lineas.Count == 0 ? NotFound() : View(lineas);
    }

    [HttpPost]
    public Task<IActionResult> RecibirSinGarantia([FromForm] RegistrarSolicitudSinGarantiaDto dto, CancellationToken ct)
        => GuardarAsync(async () => RedirectToAction(nameof(Details), new { id = await gestion.RegistrarSolicitudSinGarantiaAsync(dto, ct) }),
            () => RedirectToAction(nameof(SinGarantia), new { id = dto.IdFactura }));

    [HttpPost]
    public Task<IActionResult> Reconocer([FromRoute] int id, [FromForm] ReconocerGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.ReconocerGarantiaAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Asignar([FromRoute] int id, [FromForm] AsignarTecnicoGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.AsignarTecnicoAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Decidir([FromRoute] int id, [FromForm] DecidirCoberturaGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.DecidirCoberturaAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Orden([FromRoute] int id, [FromForm] VincularOrdenGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.VincularOrdenAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Suspension([FromRoute] int id, [FromForm] RegistrarSuspensionGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarSuspensionAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Costos([FromRoute] int id, [FromForm] RegistrarCostosAtencionDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarCostosAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Entrega([FromRoute] int id, [FromForm] RegistrarEntregaGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarEntregaAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Cerrar([FromRoute] int id, [FromForm] CerrarSolicitudGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.CerrarSolicitudAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Reemplazo([FromRoute] int id, [FromForm] RegistrarReemplazoGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarReemplazoAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> RecibirUnidad([FromRoute] int id, [FromForm] RecibirUnidadReemplazadaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RecibirUnidadReemplazadaAsync(id, dto, ct));

    private Task<IActionResult> CambiarAsync(int id, Func<Task> cambiar)
        => GuardarAsync(async () =>
        {
            await cambiar();
            return RedirectToAction(nameof(Details), new { id });
        }, () => RedirectToAction(nameof(Details), new { id }));
}
