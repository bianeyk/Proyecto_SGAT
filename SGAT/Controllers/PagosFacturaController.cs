using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.ViewModels.Factura;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class PagosFacturaController(IPagosFacturaService pagos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var factura = await pagos.ConsultarAsync(id, HttpContext.RequestAborted);
        return factura is null
            ? NotFound()
            : View(new PagoFormularioViewModel { Factura = factura, Abono = factura.Saldo, SaldoVisto = factura.Saldo });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(int id, PagoFormularioViewModel vm)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        if (!ModelState.IsValid) return await FormularioAsync(id, vm);
        try
        {
            await pagos.RegistrarAsync(vm.ADto(id), usuario, HttpContext.RequestAborted);
            TempData["Success"] = "Pago registrado.";
            return RedirectToAction(nameof(Index), new { id });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // Si el saldo cambió, el formulario vuelve limpio: conservar el valor invitaría a repetir el pago.
            if ((await pagos.ConsultarAsync(id, HttpContext.RequestAborted))?.Saldo != vm.SaldoVisto)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { id });
            }
            ModelState.AddModelError("", ex.Message);
            return await FormularioAsync(id, vm);
        }
    }

    // Vuelve a mostrar lo escrito, pero siempre con el saldo actual.
    private async Task<IActionResult> FormularioAsync(int id, PagoFormularioViewModel vm)
    {
        vm.Factura = await pagos.ConsultarAsync(id, HttpContext.RequestAborted);
        if (vm.Factura is null) return NotFound();
        ModelState.Remove(nameof(vm.SaldoVisto));
        vm.SaldoVisto = vm.Factura.Saldo;
        return View(nameof(Index), vm);
    }
}
