using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Inventario;

namespace SGAT.Web.Controllers;

// Muestra costos: el técnico no entra y el navegador no guarda copia de la página.
[Authorize(Roles = "Administrador,Gerente")]
[EnableRateLimiting(RateLimitPolicies.Search)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExistenciasController(IExistenciasService existencias) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ExistenciasIndexViewModel vm)
    {
        if (!ModelState.IsValid) return FiltrosInvalidos(nameof(Index), null);
        vm.Resultado = await existencias.ConsultarAsync(vm.ADto(), HttpContext.RequestAborted);
        vm.Pagina = PaginacionHelper.PaginaExistente(vm.Pagina, vm.Resultado.TotalCount);
        vm.Resumen = await existencias.ResumenAsync(HttpContext.RequestAborted);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(ProductoExistenciasViewModel vm)
    {
        if (vm.Id <= 0) return NotFound();
        if (!ModelState.IsValid) return FiltrosInvalidos(nameof(Details), new { id = vm.Id });
        vm.Datos = await existencias.ProductoAsync(vm.ADto(), HttpContext.RequestAborted);
        if (vm.Datos is null) return NotFound();
        vm.PaginaUnidades = PaginacionHelper.PaginaExistente(vm.PaginaUnidades, vm.Datos.Unidades.TotalCount);
        vm.PaginaMovimientos = PaginacionHelper.PaginaExistente(vm.PaginaMovimientos, vm.Datos.Movimientos.TotalCount);
        return View(vm);
    }

    private RedirectToActionResult FiltrosInvalidos(string accion, object? ruta)
    {
        TempData["Error"] = "Los filtros no son válidos.";
        return RedirectToAction(accion, ruta);
    }
}
