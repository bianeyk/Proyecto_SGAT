using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.SGAT.Domain.Enums;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

public sealed class ProductosDefectuososController(ConsultaGarantiasService consulta, IGestionGarantiasService gestion,
    IGarantiasContexto contexto, IEnumerable<IEscritorInventarioGarantias> escritores) : GarantiasControllerBase(contexto)
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index([FromQuery] FiltroGarantiasViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var estado = filtro.EstadoUnidad ?? (filtro.Serial is null && filtro.SerialFabricante is null
            ? EstadoLoteProductoEnum.DEFECTUOSO : (EstadoLoteProductoEnum?)null);
        var pagina = await consulta.LotesAsync(new(filtro.IdProducto, filtro.IdProveedor, filtro.Serial,
            filtro.SerialFabricante, estado, new(filtro.Pagina)), ct);
        return View(new ListadoGarantiasViewModel<LoteGarantiasDto>(filtro, pagina));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int pagina, CancellationToken ct)
    {
        var lote = await consulta.LoteAsync(id, ct);
        if (lote is null) return NotFound();
        pagina = Math.Clamp(pagina, PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima);
        var movimientos = await consulta.MovimientosAsync(new(IdLoteProducto: id, Pagina: new(pagina)), ct);
        return View(new DetalleUnidadGarantiaViewModel(lote, movimientos,
            new(pagina, movimientos.TotalCount, new() { ["id"] = id.ToString() }), escritores.Any()));
    }

    [HttpPost]
    public Task<IActionResult> Bloquear([FromForm] RegistrarProductoDefectuosoDto dto, CancellationToken ct)
        => CambiarAsync(dto.IdLoteProducto, () => gestion.RegistrarDefectoAsync(dto, ct));

    [HttpPost]
    public Task<IActionResult> Revision([FromForm] RegistrarProductoDefectuosoDto dto, CancellationToken ct)
        => CambiarAsync(dto.IdLoteProducto, () => gestion.IniciarRevisionAsync(dto, ct));

    [HttpPost]
    public Task<IActionResult> Recuperar([FromForm] RegistrarProductoDefectuosoDto dto, CancellationToken ct)
        => CambiarAsync(dto.IdLoteProducto, () => gestion.RecuperarUnidadAsync(dto, ct));

    [HttpPost]
    public Task<IActionResult> Baja([FromForm] RegistrarProductoDefectuosoDto dto, CancellationToken ct)
        => CambiarAsync(dto.IdLoteProducto, () => gestion.DarDeBajaAsync(dto, ct));

    private Task<IActionResult> CambiarAsync(int id, Func<Task> cambiar)
        => GuardarAsync(async () =>
        {
            await cambiar();
            return RedirectToAction(nameof(Details), new { id });
        }, () => RedirectToAction(nameof(Details), new { id }));
}
