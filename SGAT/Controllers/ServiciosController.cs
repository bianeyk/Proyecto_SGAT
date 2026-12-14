using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Servicio;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class ServiciosController(ICatalogoServiciosService servicios) : Controller
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index(ServicioIndexViewModel vm)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Index));
        vm.Resultado = await servicios.BuscarAsync(vm.Termino, vm.Pagina, HttpContext.RequestAborted);
        vm.Pagina = Math.Clamp(vm.Pagina, 1, vm.TotalPaginas);
        return View(vm);
    }

    [HttpGet]
    public IActionResult Create() => View("Formulario", new ServicioViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(ServicioViewModel vm)
    {
        vm.IdServicio = 0;
        return GuardarAsync(vm, "Servicio creado.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id) =>
        await servicios.ObtenerAsync(id, HttpContext.RequestAborted) is { } s
            ? View("Formulario", new ServicioViewModel
            {
                IdServicio = s.IdServicio, Nombre = s.Nombre, Descripcion = s.Descripcion,
                PrecioBase = s.PrecioBase, GarantiaDias = s.GarantiaDias, Activo = s.Activo
            })
            : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServicioViewModel vm) =>
        id <= 0 || id != vm.IdServicio ? NotFound() : await GuardarAsync(vm, "Servicio actualizado. Las órdenes anteriores conservan sus datos.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id)
    {
        try { await servicios.CambiarEstadoAsync(id, HttpContext.RequestAborted); }
        catch (KeyNotFoundException) { return NotFound(); }
        TempData["Success"] = "Estado del servicio actualizado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> GuardarAsync(ServicioViewModel vm, string exito)
    {
        if (!ModelState.IsValid) return View("Formulario", vm);
        try
        {
            await servicios.GuardarAsync(vm.IdServicio, vm.ADto(), HttpContext.RequestAborted);
            TempData["Success"] = exito;
            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException ex) { ModelState.AddModelError("", ex.Message); }
        return View("Formulario", vm);
    }
}
