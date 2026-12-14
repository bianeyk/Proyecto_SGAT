using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Equipo;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.ViewModels.Equipo;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente,Tecnico")]
public sealed class EquiposController(IEquipoService equipos, IClienteService clientes) : Controller
{
    [HttpGet]
    [EnableRateLimiting("SearchPolicy")]
    public async Task<IActionResult> Index(string? termino, int pagina = 1, bool? activo = null, string? estadoServicio = null)
    {
        ViewBag.Termino = termino;
        ViewBag.Pagina = Math.Clamp(pagina, 1, 1000);
        ViewBag.Activo = activo;
        ViewBag.EstadoServicio = estadoServicio;
        try { return View(await equipos.ListarAsync(termino, activo, estadoServicio, pagina, HttpContext.RequestAborted)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int pagina = 1)
    {
        ViewBag.Pagina = Math.Clamp(pagina, 1, 1000);
        var equipo = await equipos.HojaDeVidaAsync(id, pagina, HttpContext.RequestAborted);
        return equipo is null ? NotFound() : View(equipo);
    }

    [HttpGet]
    [EnableRateLimiting("SearchPolicy")]
    public async Task<IActionResult> BuscarClientes(string termino)
    {
        try { return Json(await equipos.BuscarClientesAsync(termino)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    [ActionName("Crear")]
    public async Task<IActionResult> Create(int? idCliente)
    {
        if (idCliente is null or <= 0) return RedirectToAction("Index", "Clientes");
        var vm = new EquipoViewModel { IdCliente = idCliente ?? 0 };
        await CargarOpcionesAsync(vm);
        if (vm.NombreCliente is null) return NotFound();
        return View("Crear", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Crear")]
    public async Task<IActionResult> Create([FromQuery] int idCliente, EquipoViewModel vm)
    {
        if (idCliente <= 0 || vm.IdCliente != idCliente) return BadRequest("Cliente inválido.");
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        ModelState.Remove(nameof(vm.Version)); // Solo se valida al editar.
        if (ModelState.IsValid)
        {
            try
            {
                await equipos.RegistrarAsync(ToDto(vm), usuario);
                TempData["Success"] = "Equipo registrado correctamente.";
                return RedirectToAction("Details", "Clientes", new { id = vm.IdCliente });
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        vm.IdEquipo = 0;
        await CargarOpcionesAsync(vm);
        return View("Crear", vm);
    }

    [HttpGet]
    [ActionName("Editar")]
    public async Task<IActionResult> Edit(int id)
    {
        var equipo = await equipos.GetByIdAsync(id);
        if (equipo is null) return NotFound();
        if (!equipo.ClienteActivo) return BadRequest("El cliente del equipo está inactivo.");
        var vm = new EquipoViewModel
        {
            IdEquipo = id, IdCliente = equipo.IdCliente, IdMarca = equipo.IdMarca,
            IdCategoriaDispositivo = equipo.IdCategoriaDispositivo,
            Modelo = equipo.Modelo, Serial = equipo.Serial, Descripcion = equipo.Descripcion,
            SerialGenerado = equipo.SerialGenerado,
            Version = equipo.Version
        };
        await CargarOpcionesAsync(vm, equipo);
        return View("Editar", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Editar")]
    public async Task<IActionResult> Edit(int id, EquipoViewModel vm)
    {
        if (id != vm.IdEquipo) return NotFound();
        var actual = await equipos.GetByIdAsync(id);
        if (actual is null) return NotFound();
        if (actual.IdCliente != vm.IdCliente) return BadRequest("El cliente del equipo no se puede cambiar.");
        if (ModelState.IsValid)
        {
            try
            {
                await equipos.EditarAsync(id, new(ToDto(vm), vm.Version));
                TempData["Success"] = "Equipo actualizado correctamente.";
                return RedirectToAction("Details", "Clientes", new { id = vm.IdCliente });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        await CargarOpcionesAsync(vm, actual);
        return View("Editar", vm);
    }

    [HttpPost]
    [Authorize(Roles = "Administrador,Gerente")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, bool activo, string version)
    {
        var equipo = await equipos.GetByIdAsync(id);
        if (equipo is null) return NotFound();
        try
        {
            await equipos.CambiarEstadoAsync(id, activo, version);
            TempData["Success"] = activo ? "Equipo activado." : "Equipo dado de baja. Su historial se conserva.";
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Details", "Clientes", new { id = equipo.IdCliente });
    }

    private async Task CargarOpcionesAsync(EquipoViewModel vm, EquipoDto? actual = null)
    {
        // Solo se muestran catálogos activos y el valor histórico realmente guardado.
        vm.Marcas = await equipos.GetMarcasAsync(actual?.IdMarca);
        vm.Categorias = await equipos.GetCategoriasAsync(actual?.IdCategoriaDispositivo);
        if (actual is not null)
        {
            vm.NombreCliente = actual.Cliente;
            vm.DocumentoCliente = actual.DocumentoCliente;
            return;
        }
        if (vm.IdCliente > 0)
        {
            var cliente = await clientes.GetByIdAsync(vm.IdCliente);
            if (cliente is { Activo: true })
            {
                vm.NombreCliente = cliente.Nombre;
                vm.DocumentoCliente = cliente.NumDocumento;
            }
        }
    }

    private static CrearEquipoDto ToDto(EquipoViewModel vm) =>
        new(vm.IdCliente, vm.IdMarca, vm.IdCategoriaDispositivo, vm.Modelo, vm.Serial, vm.Descripcion);
}
