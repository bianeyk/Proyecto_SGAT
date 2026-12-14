using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Inventario;
using SGAT.Domain.Constants;
using SGAT.Web.ViewModels.Compra;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class ComprasController(ICompraService compras) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ComprasIndexViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Los filtros no son válidos.";
            return RedirectToAction(nameof(Index));
        }
        vm.Resultado = await compras.ConsultarAsync(vm.ADto(), HttpContext.RequestAborted);
        vm.Proveedores = await compras.ProveedoresAsync(soloActivos: false, HttpContext.RequestAborted);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var compra = await compras.DetalleAsync(id, HttpContext.RequestAborted);
        return compra is null ? NotFound() : View(compra);
    }

    [HttpGet]
    public async Task<IActionResult> Create() => View(await CargarAsync(new()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompraFormularioViewModel vm)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        if (!ModelState.IsValid) return View(await CargarAsync(vm));
        try
        {
            var id = await compras.RegistrarAsync(vm.ADto(), usuario, HttpContext.RequestAborted);
            TempData["Success"] = "Compra registrada. Sus unidades ya están en el inventario.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return View(await CargarAsync(vm));
        }
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = RolesSistema.Administrador)]
    public async Task<IActionResult> Anular(int id, Guid operacion, string motivo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Escribe el motivo de la anulación.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await compras.AnularAsync(new(id, operacion, motivo),
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", HttpContext.RequestAborted);
            TempData["Success"] = "Compra anulada. Sus unidades salieron del inventario.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<CompraFormularioViewModel> CargarAsync(CompraFormularioViewModel vm)
    {
        if (vm.Lineas.Count == 0) vm.Lineas.Add(new());
        // Cada línea dibuja todo el catálogo: un envío manipulado no debe multiplicarlo sin límite.
        if (vm.Lineas.Count > CompraService.MaximoLineas) vm.Lineas = vm.Lineas.Take(CompraService.MaximoLineas).ToList();
        vm.Proveedores = await compras.ProveedoresAsync(soloActivos: true, HttpContext.RequestAborted);
        vm.Productos = await compras.ProductosAsync(HttpContext.RequestAborted);
        return vm;
    }
}
