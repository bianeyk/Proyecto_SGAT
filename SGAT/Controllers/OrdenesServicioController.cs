using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using SGAT.Web.ViewModels.OrdenServicio;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente,Tecnico")]
[EnableRateLimiting("SearchPolicy")]
public sealed class OrdenesServicioController(IOrdenServicioService ordenes, IEquipoService equipos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? termino, int? estado, int pagina = 1)
    {
        try
        {
            var resultado = await ordenes.ConsultarAsync(new(termino, estado, pagina), HttpContext.RequestAborted);
            ViewBag.Termino = termino;
            ViewBag.Estado = estado;
            ViewBag.Pagina = Math.Clamp(pagina, 1, 1000);
            ViewBag.Estados = await ordenes.EstadosAsync(HttpContext.RequestAborted);
            return View(resultado);
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var orden = await ObtenerSegunRolAsync(id);
        if (orden is null) return NotFound();
        if (orden.AdmiteReasignacion && User.IsInRole(RolesSistema.Gerente))
            ViewBag.Tecnicos = await ordenes.TecnicosAsync(HttpContext.RequestAborted);
        return View(orden);
    }

    [HttpGet]
    public async Task<IActionResult> BuscarEquipos(string termino)
    {
        try { return Json(await ordenes.EquiposAsync(termino, HttpContext.RequestAborted)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? idEquipo)
    {
        var vm = new OrdenServicioViewModel
        {
            IdEquipo = idEquipo ?? 0
        };
        if (idEquipo.HasValue)
        {
            await CargarEquipoAsync(vm);
            if (vm.Equipos.Count == 0) return NotFound();
        }
        return View("Formulario", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrdenServicioViewModel vm)
    {
        vm.IdOrdenServicio = 0;
        ModelState.Remove(nameof(vm.IdOrdenServicio));
        ModelState.Remove(nameof(vm.Version)); // La versión se genera al registrar la orden.
        await CargarEquipoAsync(vm);
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        if (!ModelState.IsValid) return View("Formulario", vm);
        try
        {
            var orden = await ordenes.CrearAsync(new CrearOrdenServicioDto
            { IdEquipo = vm.IdEquipo, Prioridad = vm.Prioridad, Diagnostico = vm.Diagnostico,
                Observaciones = vm.Observaciones, FechaPrometida = vm.FechaPrometida }, usuario);
            TempData["Success"] = "Orden registrada correctamente.";
            return RedirectToAction(nameof(Details), new { id = orden.IdOrdenServicio });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { ModelState.AddModelError("", ex.Message); }
        vm.IdOrdenServicio = 0;
        return View("Formulario", vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var orden = await ObtenerSegunRolAsync(id);
        if (orden is null) return NotFound();
        if (!PuedeGestionar(orden)) return Forbid();
        if (orden.EsGarantia || orden.IdEquipo is not int idEquipo)
            return BadRequest("Las órdenes de garantía se gestionan desde el módulo Garantías.");
        if (!orden.AdmiteEdicion)
        {
            TempData["Error"] = "La orden ya fue entregada, cancelada o cerrada y no admite cambios.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return View("Formulario", new OrdenServicioViewModel
        {
            IdOrdenServicio = id, IdEquipo = idEquipo, Prioridad = orden.Prioridad,
            FechaPrometida = orden.FechaPrometida, Observaciones = orden.Observaciones,
            Version = orden.Version, Equipos = [new(idEquipo, orden.Equipo)]
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OrdenServicioViewModel vm)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        if (id != vm.IdOrdenServicio) return NotFound();
        var actual = await ObtenerSegunRolAsync(id);
        if (actual is null) return NotFound();
        if (!PuedeGestionar(actual)) return Forbid();
        if (actual.EsGarantia || actual.IdEquipo is not int idEquipo)
            return BadRequest("Las órdenes de garantía se gestionan desde el módulo Garantías.");
        vm.Equipos = [new(idEquipo, actual.Equipo)];
        if (!ModelState.IsValid) return View("Formulario", vm);
        try
        {
            await ordenes.ActualizarAsync(id, new(vm.Prioridad, vm.FechaPrometida, vm.Observaciones, vm.Version, usuario,
                !User.IsInRole(RolesSistema.Tecnico)),
                HttpContext.RequestAborted);
            TempData["Success"] = "Orden actualizada.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { ModelState.AddModelError("", ex.Message); }
        return View("Formulario", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador,Gerente")]
    public async Task<IActionResult> CambiarEstado(int id, EstadoOrdenViewModel vm)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        if (!ModelState.IsValid) return BadRequest("Verifica el estado, el comentario y la versión.");
        var orden = await ordenes.DetalleAsync(id, HttpContext.RequestAborted);
        if (orden is null) return NotFound();
        if (orden.EsGarantia || !orden.IdEquipo.HasValue)
            return BadRequest("Las órdenes de garantía se gestionan desde el módulo Garantías.");
        try
        {
            await ordenes.CambiarEstadoAsync(id, new CambiarEstadoDto
            { IdEstadoServicio = vm.IdEstadoServicio, Comentario = vm.Comentario, MotivoSinCobro = vm.MotivoSinCobro, Version = vm.Version }, usuario);
            var actual = await ordenes.DetalleAsync(id, HttpContext.RequestAborted);
            TempData["Success"] = actual switch
            {
                { FechaCierreAdministrativo: not null } => "Entrega registrada. La orden quedó cerrada.",
                { FechaEntrega: not null } => "Entrega registrada. Falta el cierre administrativo.",
                _ => "Estado actualizado. El historial se conserva."
            };
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador,Gerente")]
    public async Task<IActionResult> DefinirGarantia(int id, GarantiaOrdenViewModel vm)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Los plazos de garantía van de 1 a 3650 días.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await ordenes.DefinirGarantiaAsync(id, vm.ADto(), usuario);
            TempData["Success"] = "Plazos de garantía guardados. Empiezan con la entrega.";
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador,Gerente")]
    public async Task<IActionResult> Cerrar(int id, string version)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        try
        {
            await ordenes.CerrarAsync(id, version, usuario);
            TempData["Success"] = "Orden cerrada. El equipo queda libre para otra orden.";
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RolesSistema.Gerente)]
    public async Task<IActionResult> Reasignar(int id, string idTecnico, string? motivo, string version)
    {
        var usuario = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        try
        {
            await ordenes.ReasignarTecnicoAsync(id, new(idTecnico, motivo, version), usuario);
            TempData["Success"] = "Orden reasignada. El historial y el diagnóstico anterior se conservan.";
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    // A un técnico le llegan sin importes las órdenes que no tiene a su cargo.
    private Task<OrdenServicioDto?> ObtenerSegunRolAsync(int id) => User.IsInRole(RolesSistema.Tecnico)
        ? ordenes.DetalleParaTecnicoAsync(
            id, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", HttpContext.RequestAborted)
        : ordenes.DetalleAsync(id, HttpContext.RequestAborted);

    private bool PuedeGestionar(OrdenServicioDto orden) => !User.IsInRole(RolesSistema.Tecnico)
        || orden.IdTecnico == User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task CargarEquipoAsync(OrdenServicioViewModel vm)
    {
        if (vm.IdEquipo <= 0) return;
        var equipo = await equipos.GetByIdAsync(vm.IdEquipo);
        if (equipo is { Activo: true, ClienteActivo: true })
            vm.Equipos = [new(equipo.IdEquipo, $"{equipo.Cliente} — {equipo.Marca} {equipo.Modelo} / {equipo.Serial}")];
    }
}
