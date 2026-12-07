using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.ViewModels.Factura;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class FacturasController(IFacturaService facturas) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await facturas.GetTodasAsync());

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var factura = await facturas.GetByIdAsync(id);
        return factura is null ? NotFound() : View(factura);
    }

    [HttpGet]
    public async Task<IActionResult> Create() => View("Formulario", await FormularioAsync(new()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FacturaFormularioViewModel vm) =>
        await GuardarAsync(vm, crear: true);

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var factura = await facturas.GetByIdAsync(id);
        if (factura is null) return NotFound();
        if (factura.FacturaElectronicaEstado == "VALIDADA")
        {
            TempData["Error"] = "Una factura validada se corrige con nota crédito o débito.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var vm = new FacturaFormularioViewModel
        {
            IdFactura = id, IdCliente = factura.IdCliente, MetodoPago = factura.MetodoPago,
            FechaFactura = factura.FechaFactura,
            Observaciones = factura.Observaciones, FacturaElectronica = factura.FacturaElectronicaEstado is not null,
            Detalles = factura.Detalles.Count > 0 ? factura.Detalles : [new()]
        };
        return View("Formulario", await FormularioAsync(vm));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FacturaFormularioViewModel vm)
    {
        if (id != vm.IdFactura) return NotFound();
        return await GuardarAsync(vm, crear: false);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(int id) => await EjecutarAsync(
        () => facturas.AnularAsync(id, Usuario()), "Factura anulada.", id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id) => await EjecutarAsync(
        () => facturas.EliminarAsync(id, Usuario()), "Factura eliminada.", null);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReintentarFactus(int id)
    {
        try
        {
            await facturas.ReintentarFacturaElectronicaAsync(id, HttpContext.RequestAborted);
            TempData["Success"] = "Solicitud enviada a Factus.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
        { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> GuardarAsync(FacturaFormularioViewModel vm, bool crear)
    {
        if (!ModelState.IsValid) return View("Formulario", await FormularioAsync(vm));
        try
        {
            var resultado = crear
                ? await facturas.CrearAsync(vm.ADto(), Usuario())
                : await facturas.ActualizarAsync(vm.IdFactura, vm.ADto(), Usuario());
            TempData["Success"] = "Factura guardada.";
            return RedirectToAction(nameof(Details), new { id = resultado.IdFactura });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Formulario", await FormularioAsync(vm));
        }
    }

    private async Task<FacturaFormularioViewModel> FormularioAsync(FacturaFormularioViewModel vm)
    {
        vm.Clientes = await facturas.ClientesActivosAsync(HttpContext.RequestAborted);
        vm.Productos = await facturas.ProductosActivosAsync(HttpContext.RequestAborted);
        return vm;
    }

    private async Task<IActionResult> EjecutarAsync(Func<Task<bool>> accion, string exito, int? id)
    {
        try
        {
            await accion();
            TempData["Success"] = exito;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
        { TempData["Error"] = ex.Message; }
        return id.HasValue ? RedirectToAction(nameof(Details), new { id }) : RedirectToAction(nameof(Index));
    }

    private string Usuario() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
}
