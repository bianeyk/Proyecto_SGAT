using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

public sealed class GarantiasClientesController(ConsultaGarantiasService consulta, IGestionGarantiasService gestion,
    IGarantiasContexto contexto, IEnumerable<IEscritorInventarioGarantias> escritores) : GarantiasControllerBase(contexto)
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index([FromQuery] FiltroGarantiasViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var resultado = await consulta.ClientesAsync(new(filtro.IdCliente, filtro.IdFactura, filtro.IdProducto,
            Pagina: new(filtro.Pagina), Serial: filtro.Serial), ct);
        return View(new ListadoGarantiasViewModel<CoberturaClienteDto>(filtro, resultado));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int pagina, CancellationToken ct)
    {
        pagina = Math.Clamp(pagina, PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima);
        var detalle = await consulta.ClienteAsync(new(id, new(pagina)), ct);
        return detalle is null ? NotFound() : View(new DetalleClienteGarantiaViewModel(detalle,
            new(pagina, detalle.Atenciones.TotalCount, new() { ["id"] = id.ToString() })));
    }

    [HttpGet]
    public async Task<IActionResult> Atencion(int id, CancellationToken ct)
    {
        var detalle = await consulta.AtencionAsync(id, ct);
        if (detalle is null) return NotFound();
        var neto = await consulta.NetoDocumentadoAsync(detalle.Atencion, ct);
        return View(new DetalleAtencionGarantiaViewModel(detalle, escritores.Any(), neto));
    }

    [HttpPost]
    public Task<IActionResult> CrearAtencion([FromForm] RegistrarAtencionGarantiaDto dto, CancellationToken ct)
        => GuardarAsync(async () => RedirectToAction(nameof(Atencion), new { id = await gestion.RegistrarAtencionAsync(dto, ct) }),
            () => RedirectToAction(nameof(Details), new { id = dto.IdGarantiaCliente }));

    [HttpPost]
    public Task<IActionResult> Cobertura([FromRoute] int id, [FromForm] DecidirCoberturaGarantiaDto dto, CancellationToken ct)
        => CambiarAtencionAsync(id, () => gestion.DecidirCoberturaAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Suspension([FromRoute] int id, [FromForm] RegistrarSuspensionGarantiaDto dto, CancellationToken ct)
        => CambiarAtencionAsync(id, () => gestion.RegistrarSuspensionAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Entrega([FromRoute] int id, [FromForm] RegistrarEntregaGarantiaDto dto, CancellationToken ct)
        => CambiarAtencionAsync(id, () => gestion.RegistrarEntregaAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Costos([FromRoute] int id, [FromForm] RegistrarCostosAtencionDto dto, CancellationToken ct)
        => CambiarAtencionAsync(id, () => gestion.RegistrarCostosAtencionAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Reemplazo([FromRoute] int id, [FromForm] RegistrarReemplazoGarantiaDto dto, CancellationToken ct)
        => GuardarAsync(async () => RedirectToAction(nameof(Details), new { id = await gestion.RegistrarReemplazoAsync(id, dto, ct) }),
            () => RedirectToAction(nameof(Atencion), new { id }));

    private Task<IActionResult> CambiarAtencionAsync(int id, Func<Task> cambiar)
        => GuardarAsync(async () =>
        {
            await cambiar();
            return RedirectToAction(nameof(Atencion), new { id });
        }, () => RedirectToAction(nameof(Atencion), new { id }));
}
