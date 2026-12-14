using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

public sealed class GarantiasClientesController(ConsultaGarantiasService consulta, IGestionGarantiasService gestion,
    IGarantiasContexto contexto) : GarantiasControllerBase(contexto)
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index([FromQuery] FiltroGarantiasViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var resultado = await consulta.ClientesAsync(new(filtro.IdCliente, filtro.IdFactura, filtro.IdProducto,
            Pagina: new(filtro.Pagina), Serial: filtro.Serial, IdOrden: filtro.IdOrden), ct);
        return View(new ListadoGarantiasViewModel<CoberturaClienteDto>(filtro, resultado));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int pagina, CancellationToken ct)
    {
        pagina = Math.Clamp(pagina, PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima);
        var detalle = await consulta.ClienteAsync(new(id, new(pagina)), ct);
        return detalle is null ? NotFound() : View(new DetalleClienteGarantiaViewModel(detalle,
            new(pagina, Math.Max(detalle.Solicitudes.TotalCount, detalle.AtencionesAnteriores.TotalCount), new() { ["id"] = id.ToString() })));
    }

    [HttpGet]
    public async Task<IActionResult> Atencion(int id, CancellationToken ct)
    {
        var detalle = await consulta.AtencionAsync(id, ct);
        if (detalle is null) return NotFound();
        var neto = await consulta.NetoDocumentadoAsync(detalle.Atencion, ct);
        return View(new DetalleAtencionGarantiaViewModel(detalle, neto));
    }

    [HttpPost]
    public Task<IActionResult> Costos([FromRoute] int id, [FromForm] RegistrarCostosAtencionDto dto, CancellationToken ct)
        => CambiarAtencionAsync(id, () => gestion.RegistrarCostosAtencionAsync(id, dto, ct));

    private Task<IActionResult> CambiarAtencionAsync(int id, Func<Task> cambiar)
        => GuardarAsync(async () =>
        {
            await cambiar();
            return RedirectToAction(nameof(Atencion), new { id });
        }, () => RedirectToAction(nameof(Atencion), new { id }));
}
