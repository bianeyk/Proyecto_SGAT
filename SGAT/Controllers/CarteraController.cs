using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Cartera;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Cartera;
using SGAT.Web.ViewModels.Cartera;
using SGAT.Web.ViewModels.Factura;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class CarteraController(ICarteraService cartera) : Controller
{
    private const string DatosIncompletos = "Revisa los datos del formulario.";

    [HttpGet]
    public async Task<IActionResult> Index(string? cliente, int pagina = 1)
    {
        var resultado = await cartera.ConsultarAsync(cliente, pagina, HttpContext.RequestAborted);
        var paginas = Math.Max(1, (int)Math.Ceiling(resultado.TotalClientes / (double)CarteraService.PorPagina));
        return View(new CarteraIndexViewModel(resultado, cliente, Math.Clamp(pagina, 1, paginas), paginas));
    }

    [HttpGet]
    public async Task<IActionResult> Cliente(int id) =>
        await cartera.ClienteAsync(id, HttpContext.RequestAborted) is { } cuenta ? View(cuenta) : NotFound();

    [HttpGet]
    public async Task<IActionResult> Orden(int id) =>
        await cartera.OrdenAsync(id, HttpContext.RequestAborted) is { } cuenta ? View(Vista(cuenta, new() { Abono = cuenta.Saldo })) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Pagar(int id, PagoFormularioViewModel vm)
    {
        if (Usuario() is not { } usuario) return Forbid();
        if (ModelState.IsValid)
        {
            try
            {
                await cartera.RegistrarPagoAsync(vm.ADto(id), usuario, HttpContext.RequestAborted);
                TempData["Success"] = "Pago registrado.";
                return RedirectToAction(nameof(Orden), new { id });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { ModelState.AddModelError("", ex.Message); }
        }
        if (await cartera.OrdenAsync(id, HttpContext.RequestAborted) is not { } cuenta) return NotFound();
        // Si el saldo cambió, el formulario vuelve limpio: conservar el valor invitaría a repetir el pago.
        if (cuenta.Saldo != vm.SaldoVisto || !cuenta.AdmitePago)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? DatosIncompletos;
            return RedirectToAction(nameof(Orden), new { id });
        }
        return View(nameof(Orden), Vista(cuenta, vm));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Autorizar(int id, CreditoViewModel vm) => GuardarAsync(id, "Crédito autorizado.", usuario =>
        cartera.AutorizarCreditoAsync(id, new AutorizarCreditoDto(vm.Vencimiento!.Value, vm.Observaciones, vm.SaldoVisto),
            usuario, HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Retirar(int id, string? motivo) => GuardarAsync(id, "Crédito retirado.", usuario =>
        cartera.RetirarCreditoAsync(id, motivo, usuario, HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> CambiarVencimiento(int id, VencimientoViewModel vm) => GuardarAsync(id, "Vencimiento actualizado.", usuario =>
        cartera.CambiarVencimientoOrdenAsync(id, vm.ADto(), usuario, HttpContext.RequestAborted));

    private async Task<IActionResult> GuardarAsync(int id, string exito, Func<string, Task> guardar)
    {
        if (Usuario() is not { } usuario) return Forbid();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? DatosIncompletos;
            return RedirectToAction(nameof(Orden), new { id });
        }
        try
        {
            await guardar(usuario);
            TempData["Success"] = exito;
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Orden), new { id });
    }

    private static CuentaOrdenViewModel Vista(CuentaOrdenDto cuenta, PagoFormularioViewModel pago)
    {
        pago.SaldoVisto = pago.Saldo = cuenta.Saldo;
        pago.Desde = cuenta.FechaIngreso.Date;
        return new() { Cuenta = cuenta, Pago = pago };
    }

    private string? Usuario() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) is { } id && !string.IsNullOrWhiteSpace(id) ? id : null;
}
