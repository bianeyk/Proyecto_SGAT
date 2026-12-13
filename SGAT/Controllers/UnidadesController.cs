using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Inventario;
using SGAT.Domain.Constants;
using SGAT.Web.ViewModels.Inventario;

namespace SGAT.Web.Controllers;

// Muestra costos: el técnico no entra y el navegador no guarda copia de la página.
[Authorize(Roles = RolesSistema.Administrador + "," + RolesSistema.Gerente)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UnidadesController(IUnidadesInventarioService unidades, IExistenciasService existencias) : Controller
{
    private string Usuario => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var unidad = await unidades.ObtenerAsync(id, HttpContext.RequestAborted);
        return unidad is null ? NotFound() : View(unidad);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cambiar(int id, CambiarUnidadViewModel vm)
    {
        if (!ModelState.IsValid || vm.Accion is not { } accion)
            return Volver(id, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                .FirstOrDefault(m => m.Length > 0) ?? "Los datos enviados no son válidos.");
        if (!User.IsInRole(RolesSistema.Administrador))
        {
            if (await unidades.ObtenerAsync(id, HttpContext.RequestAborted) is not { } unidad) return NotFound();
            if (AccionesUnidad.SoloAdministrador(accion, unidad)) return Forbid();
        }
        try
        {
            await unidades.CambiarAsync(new(id, accion, vm.Motivo, vm.Version, vm.Operacion), Usuario, HttpContext.RequestAborted);
            TempData["Success"] = $"Cambio registrado: {accion.Texto().Titulo}.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Volver(id, ex.Message);
        }
    }

    [HttpGet, Authorize(Roles = RolesSistema.Administrador)]
    public async Task<IActionResult> Ingresar(int id) => await FormularioAsync(new() { IdProducto = id });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = RolesSistema.Administrador)]
    public async Task<IActionResult> Ingresar(int id, IngresoPropioViewModel vm)
    {
        vm.IdProducto = id;
        if (!ModelState.IsValid) return await FormularioAsync(vm);
        try
        {
            var creadas = await unidades.IngresarAsync(vm.ADto(), Usuario, HttpContext.RequestAborted);
            TempData["Success"] = creadas.Count == 1
                ? "Unidad registrada, en revisión. Recupérala cuando compruebes que sirve."
                : $"{creadas.Count} unidades registradas, en revisión. Recupera cada una cuando compruebes que sirve.";
            return RedirectToAction("Details", "Existencias", new { id, Estado = "EN_REVISION" });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormularioAsync(vm);
        }
    }

    private async Task<IActionResult> FormularioAsync(IngresoPropioViewModel vm)
    {
        var filtro = new FiltroProductoExistenciasDto(vm.IdProducto, null, null, null, 1, 1);
        if (await existencias.ProductoAsync(filtro, HttpContext.RequestAborted) is not { Producto: { Activo: true } producto }) return NotFound();
        vm.Producto = producto.Nombre;
        return View(nameof(Ingresar), vm);
    }

    private RedirectToActionResult Volver(int id, string error)
    {
        TempData["Error"] = error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
