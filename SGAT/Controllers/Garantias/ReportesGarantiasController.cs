using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.SGAT.Domain.Enums;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

public sealed class ReportesGarantiasController(ConsultaGarantiasService consulta, IGarantiasContexto contexto)
    : GarantiasControllerBase(contexto)
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index([FromQuery] FiltroGarantiasViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var costos = await consulta.CostosAsync(new(IdProveedor: filtro.IdProveedor, IdProducto: filtro.IdProducto,
            Estado: filtro.Estado, Pagina: new(filtro.Pagina)), ct);
        return View(new ListadoGarantiasViewModel<CostoReclamoProveedorDto>(filtro, costos));
    }

    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Reemplazos([FromQuery] FiltroGarantiasViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var movimientos = await consulta.MovimientosAsync(new(IdProducto: filtro.IdProducto,
            Tipo: TipoMovimientoEnum.SALIDA_REEMPLAZO_CLIENTE, Pagina: new(filtro.Pagina)), ct);
        return View(new ListadoGarantiasViewModel<MovimientoGarantiasDto>(filtro, movimientos));
    }
}
