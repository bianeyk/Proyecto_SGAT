using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.ViewModels.Factura;
using System.ComponentModel.DataAnnotations;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class FacturasController(IFacturaService facturas, IFactusService? factus = null) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await facturas.GetTodasAsync());

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var factura = await facturas.GetByIdAsync(id);
        if (factura is null) return NotFound();
        if (factura.IdOrdenServicio is null && factura.Estado != "ANULADA")
            ViewBag.Ordenes = (await facturas.OrdenesFacturablesAsync(HttpContext.RequestAborted))
                .Where(o => o.IdCliente == factura.IdCliente).ToList();
        return View(factura);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? idOrden)
    {
        var vm = await FormularioAsync(new());
        if (idOrden is null) return View("Formulario", vm);
        if (vm.Ordenes.SingleOrDefault(o => o.IdOrdenServicio == idOrden) is not { } orden)
        {
            TempData["Error"] = "La orden no admite una factura. Revisa su resultado, su estado y si ya tiene una.";
            return RedirectToAction("Details", "OrdenesServicio", new { id = idOrden });
        }
        vm.IdOrdenServicio = orden.IdOrdenServicio;
        vm.IdCliente = orden.IdCliente;
        vm.Detalles = [new() { Tipo = "SERVICIO", Cantidad = 1, PrecioUnitario = orden.CostoTotal,
            Descripcion = $"Servicio técnico, orden {orden.Codigo}" }];
        return View("Formulario", vm);
    }

    // Sin costos ni datos de compra: solo lo necesario para elegir la unidad que se entrega.
    [HttpGet]
    public async Task<IActionResult> Unidades(int idProducto) =>
        Json(await facturas.UnidadesDisponiblesAsync(idProducto, HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Entregar(int id) => await EjecutarAsync(async () =>
    {
        await facturas.EntregarProductosAsync(id, Usuario());
        return true;
    }, "Entrega registrada. Los productos salieron del inventario.", id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DefinirGarantia(int id, int dias) => await EjecutarAsync(async () =>
    {
        await facturas.DefinirGarantiaAsync(id, dias, Usuario());
        return true;
    }, "Garantía definida.", id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VincularOrden(int id, int idOrden) => await EjecutarAsync(async () =>
    {
        await facturas.VincularOrdenAsync(id, idOrden, Usuario());
        return true;
    }, "Factura vinculada a la orden.", id);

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
        if (!factura.AdmiteEdicion)
        {
            TempData["Error"] = "Solo se edita una factura pendiente, sin pagos y sin entregar.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var vm = new FacturaFormularioViewModel
        {
            GarantiaDias = factura.GarantiaDias > 0 ? factura.GarantiaDias : null,
            FechaVencimiento = factura.FechaVencimiento?.ToString("yyyy-MM-dd"),
            IdFactura = id, IdCliente = factura.IdCliente, IdOrdenServicio = factura.IdOrdenServicio, MetodoPago = factura.MetodoPago,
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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarCorreo(int id, string email)
    {
        if (factus is null)
        {
            TempData["Error"] = "El servicio de Factus no está disponible.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!new EmailAddressAttribute().IsValid(email))
        {
            TempData["Error"] = "Ingresa un correo electrónico válido.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var factura = await facturas.GetByIdAsync(id);
        if (factura is null) return NotFound();
        if (factura.FacturaElectronicaEstado != "VALIDADA" ||
            string.IsNullOrWhiteSpace(factura.NumeroFacturaFactus))
        {
            TempData["Error"] = "Solo puedes enviar facturas electrónicas validadas por Factus.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var respuesta = await factus.EnviarCorreoAsync(
                factura.NumeroFacturaFactus,
                new EnviarCorreoFactusDto(email.Trim()),
                HttpContext.RequestAborted);

            if (respuesta.CodigoHttp is >= 200 and < 300)
                TempData["Success"] = $"Factura enviada a {email.Trim()}.";
            else
                TempData["Error"] = $"Factus rechazó el envío ({respuesta.CodigoHttp}): " +
                    ObtenerMensajeFactus(respuesta.Contenido);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private static string ObtenerMensajeFactus(System.Text.Json.JsonElement contenido)
    {
        if (contenido.ValueKind == System.Text.Json.JsonValueKind.Object &&
            contenido.TryGetProperty("message", out var mensaje) &&
            mensaje.ValueKind == System.Text.Json.JsonValueKind.String)
        {
            var texto = mensaje.GetString()!;
            if (contenido.TryGetProperty("data", out var datos) &&
                datos.ValueKind == System.Text.Json.JsonValueKind.Object &&
                datos.TryGetProperty("errors", out var errores))
                return $"{texto} Detalles: {errores}";

            return texto;
        }

        return contenido.ValueKind == System.Text.Json.JsonValueKind.Undefined
            ? "Factus no devolvió detalles."
            : contenido.ToString();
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
            if (crear && vm.EntregarAhora && resultado.PorEntregar) await EntregarAlCrearAsync(resultado);
            return RedirectToAction(nameof(Details), new { id = resultado.IdFactura });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Formulario", await FormularioAsync(vm));
        }
    }

    // La factura ya quedó guardada: si la entrega no se puede registrar, se avisa y queda pendiente.
    private async Task EntregarAlCrearAsync(FacturaDto factura)
    {
        try
        {
            await facturas.EntregarProductosAsync(factura.IdFactura, Usuario());
            TempData["Success"] = "Factura guardada y productos entregados.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            TempData["Error"] = "La factura se guardó, pero falta registrar la entrega. " + ex.Message;
        }
    }

    private async Task<FacturaFormularioViewModel> FormularioAsync(FacturaFormularioViewModel vm)
    {
        vm.Clientes = await facturas.ClientesActivosAsync(HttpContext.RequestAborted);
        vm.Productos = await facturas.ProductosActivosAsync(HttpContext.RequestAborted);
        vm.Ordenes = await facturas.OrdenesFacturablesAsync(HttpContext.RequestAborted);
        // Al editar, la orden ya vinculada no está entre las facturables.
        if (vm.IdFactura != 0) vm.CodigoOrden = (await facturas.GetByIdAsync(vm.IdFactura))?.CodigoOrden;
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
