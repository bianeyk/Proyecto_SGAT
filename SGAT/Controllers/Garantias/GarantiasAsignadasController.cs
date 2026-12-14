using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.Domain.Constants;
using SGAT.SGAT.Domain.Enums;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

// Trabajo del técnico: solo ve y diagnostica las garantías que le asignaron.
[Authorize(Roles = RolesSistema.Tecnico)]
public sealed class GarantiasAsignadasController(ConsultaGarantiasService consulta, IGestionGarantiasService gestion,
    IGarantiasContexto contexto) : OperacionGarantiasController
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (contexto.IdTecnico is null)
            context.Result = Forbid();
    }

    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index(EstadoSolicitudGarantiaEnum? estado, CancellationToken ct, int pagina = 1)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        pagina = Math.Clamp(pagina, PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima);
        var resultado = await consulta.AsignadasAsync(estado, pagina, ct);
        return View(new GarantiasAsignadasViewModel(estado, resultado,
            new(pagina, resultado.TotalCount, new() { ["estado"] = estado?.ToString() })));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
        => await consulta.AsignadaAsync(id, ct) is { } ficha ? View(ficha) : NotFound();

    [HttpPost]
    public Task<IActionResult> Diagnostico([FromRoute] int id, [FromForm] RegistrarDiagnosticoGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarDiagnosticoAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Resultado([FromRoute] int id, [FromForm] RegistrarResultadoGarantiaDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarResultadoAsync(id, dto, ct));

    private Task<IActionResult> CambiarAsync(int id, Func<Task> cambiar)
        => GuardarAsync(async () =>
        {
            await cambiar();
            return RedirectToAction(nameof(Details), new { id });
        }, () => RedirectToAction(nameof(Details), new { id }));
}
