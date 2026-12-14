
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Servicio;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Web.Security;
using System.ComponentModel.DataAnnotations;

namespace SGAT.Web.Controllers
{
    [Authorize(Roles = RolesSistema.ModuloTecnico)]
    [AutoValidateAntiforgeryToken]
    public class TecnicoController : Controller
    {
        private readonly ITecnicoService _tecnicoService;
        private readonly UserManager<ApplicationUser> _userManager;

        public TecnicoController(
            ITecnicoService tecnicoService,
            UserManager<ApplicationUser> userManager)
        {
            _tecnicoService = tecnicoService;
            _userManager = userManager;
        }

        // ==========================================
        // VISTAS MVC
        // ==========================================

        [HttpGet("/Tecnico")]
        [HttpGet("/Tecnico/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Index()
        {
            var ordenes = await _tecnicoService
                .ObtenerOrdenesAsync(
                    tecnicoId: TecnicoAsignado,
                    incluirDisponibles: TecnicoAsignado is not null,
                    cancellationToken: HttpContext.RequestAborted);

            return View(ordenes);
        }

        [HttpGet("/Tecnico/Detalle/{id:int}")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Detalle(
            [Range(1, int.MaxValue)] int id)
        {
            if (!ModelState.IsValid)
            {
                return NotFound();
            }

            var detalle = await _tecnicoService
                .ObtenerDetalleOrdenAsync(
                    id,
                    TecnicoAsignado,
                    HttpContext.RequestAborted);

            if (detalle is null)
            {
                return NotFound();
            }

            return View(detalle);
        }

        // ==========================================
        // LIBERAR LA ORDEN
        // ==========================================

        [HttpPost("/Tecnico/Liberar/{id:int}")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Liberar(int id, string version)
        {
            try
            {
                await _tecnicoService.LiberarOrdenAsync(
                    new CambioResponsableDto(id, version),
                    ObtenerUsuarioId()!,
                    HttpContext.RequestAborted);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Detalle), new { id });
            }

            TempData["Success"] = "Liberaste la orden. Otro técnico ya puede tomarla.";
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // REEVALUAR UNA ORDEN TERMINADA
        // ==========================================

        [HttpPost("/Tecnico/Reevaluar/{id:int}")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Reevaluar(int id, string version, string? motivo)
        {
            try
            {
                await _tecnicoService.ReevaluarOrdenAsync(
                    new ReevaluarOrdenDto(id, version, motivo),
                    ObtenerUsuarioId()!,
                    HttpContext.RequestAborted);

                TempData["Success"] = "La orden volvió a diagnóstico. El resultado anterior se conserva.";
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Detalle), new { id });
        }

        // ==========================================
        // REPUESTOS DE LA ORDEN
        // ==========================================

        [HttpGet("/api/tecnico/repuestos")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [EnableRateLimiting(RateLimitPolicies.Search)]
        public async Task<IActionResult> BuscarRepuestos([FromQuery] string? termino)
        {
            try
            {
                return Ok(await _tecnicoService.BuscarRepuestosAsync(
                    termino, HttpContext.RequestAborted));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpGet("/api/tecnico/repuestos/{idProducto:int}/unidades")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        public async Task<IActionResult> UnidadesDeRepuesto(int idProducto) =>
            Ok(await _tecnicoService.UnidadesDeRepuestoAsync(
                idProducto, HttpContext.RequestAborted));

        [HttpPost("/Tecnico/ReservarRepuesto/{id:int}")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public Task<IActionResult> ReservarRepuesto(
            int id, string version, Guid operacion, int idProducto, int? idUnidad) =>
            CambiarRepuestosAsync(id, "Repuesto reservado para esta orden.", () =>
                _tecnicoService.ReservarRepuestoAsync(
                    new ReservarRepuestoDto(id, version, operacion, idProducto, idUnidad),
                    ObtenerUsuarioId()!,
                    HttpContext.RequestAborted));

        [HttpPost("/Tecnico/CambiarRepuesto/{id:int}")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public Task<IActionResult> CambiarRepuesto(
            int id, string version, int idRepuesto, [Required] AccionRepuesto? accion, string? motivo) =>
            CambiarRepuestosAsync(id, "Repuesto actualizado. El cambio queda en la bitácora.", () =>
                _tecnicoService.CambiarRepuestoAsync(
                    new CambiarRepuestoDto(id, version, idRepuesto, accion!.Value, motivo),
                    ObtenerUsuarioId()!,
                    HttpContext.RequestAborted));

        [HttpPost("/Tecnico/AgregarServicio/{id:int}")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public Task<IActionResult> AgregarServicio(
            int id, string version, int idServicio, string? observacion) =>
            CambiarRepuestosAsync(id, "Servicio agregado a la orden.", () =>
                _tecnicoService.AgregarServicioAsync(
                    new AgregarServicioOrdenDto(id, version, idServicio, observacion),
                    ObtenerUsuarioId()!,
                    HttpContext.RequestAborted));

        [HttpPost("/Tecnico/QuitarServicio/{id:int}")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public Task<IActionResult> QuitarServicio(
            int id, string version, int idDetalle) =>
            CambiarRepuestosAsync(id, "Servicio retirado de la orden.", () =>
                _tecnicoService.QuitarServicioAsync(
                    new QuitarServicioOrdenDto(id, version, idDetalle),
                    ObtenerUsuarioId()!,
                    HttpContext.RequestAborted));

        private async Task<IActionResult> CambiarRepuestosAsync(
            int id, string mensaje, Func<Task> accion)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Los datos no son válidos. Recarga la página.";
                return RedirectToAction(nameof(Detalle), new { id });
            }

            try
            {
                await accion();
                TempData["Success"] = mensaje;
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Detalle), new { id });
        }

        // ==========================================
        // CONSULTAR ÓRDENES
        // ==========================================

        [HttpGet("/api/tecnico/ordenes")]
        public async Task<IActionResult> ObtenerOrdenes(
            [FromQuery]
            [Range(1, int.MaxValue,
                ErrorMessage = "El estado debe ser un número entero positivo.")]
            int? estadoId,

            [FromQuery]
            [StringLength(450,
                ErrorMessage = "El ID del técnico no puede superar los 450 caracteres.")]
            string? tecnicoId)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var ordenes = await _tecnicoService
                .ObtenerOrdenesAsync(
                    estadoId,
                    TecnicoAsignado ?? tecnicoId,
                    TecnicoAsignado is not null,
                    HttpContext.RequestAborted);

            return Ok(ordenes);
        }

        // ==========================================
        // CONSULTAR DETALLE
        // ==========================================

        [HttpGet("/api/tecnico/ordenes/{id:int}")]
        [HttpGet("/api/tecnico/{id:int}")]
        public async Task<IActionResult> ObtenerDetalleOrden(
            [Range(1, int.MaxValue,
                ErrorMessage = "El identificador de la orden debe ser positivo.")]
            int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var detalle = await _tecnicoService
                .ObtenerDetalleOrdenAsync(
                    id,
                    TecnicoAsignado,
                    HttpContext.RequestAborted);

            if (detalle is null)
            {
                return NotFound(
                    "La orden especificada no está disponible.");
            }

            return Ok(detalle);
        }

        // ==========================================
        // INICIAR DIAGNÓSTICO
        // ==========================================

        [HttpPost("/api/tecnico/iniciar-diagnostico")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        public async Task<IActionResult> IniciarDiagnostico(
            [FromBody] IniciarDiagnosticoDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var actorId = ObtenerUsuarioId();

            if (actorId is null)
            {
                return Unauthorized();
            }

            var exito = await _tecnicoService
                .IniciarDiagnosticoAsync(
                    dto,
                    actorId,
                    HttpContext.RequestAborted);

            if (!exito)
            {
                return NotFound(
                    "La orden no está disponible para iniciar el diagnóstico.");
            }

            return Ok(new
            {
                mensaje = "Diagnóstico iniciado exitosamente.",
                ordenId = dto.OrdenId
            });
        }

        // ==========================================
        // REGISTRAR DIAGNÓSTICO
        // ==========================================

        [HttpPost("/api/tecnico/diagnostico")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        public async Task<IActionResult> RegistrarDiagnostico(
            [FromBody] RegistrarDiagnosticoDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var actorId = ObtenerUsuarioId();

            if (actorId is null)
            {
                return Unauthorized();
            }

            bool exito;

            try
            {
                exito = await _tecnicoService
                    .RegistrarDiagnosticoAsync(
                        dto,
                        actorId,
                        HttpContext.RequestAborted);
            }
            catch (InvalidOperationException ex) when (ex.InnerException is null)
            {
                return Conflict(new { mensaje = ex.Message });
            }

            if (!exito)
            {
                return NotFound(
                    "La orden no está disponible para registrar el diagnóstico.");
            }

            return Ok(new
            {
                mensaje = "Diagnóstico técnico registrado satisfactoriamente.",
                ordenId = dto.OrdenId,
                progreso = dto.Progreso
            });
        }

        // ==========================================
        // AGREGAR NOTA A BITÁCORA
        // ==========================================

        [HttpPost("/api/tecnico/bitacora")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        public async Task<IActionResult> AgregarNotaBitacora(
            [FromBody] AgregarNotaBitacoraDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var actorId = ObtenerUsuarioId();

            if (actorId is null)
            {
                return Unauthorized();
            }

            var exito = await _tecnicoService
                .AgregarNotaBitacoraAsync(
                    dto,
                    actorId,
                    HttpContext.RequestAborted);

            if (!exito)
            {
                return NotFound(
                    "La orden no está disponible para registrar notas.");
            }

            return StatusCode(201, new
            {
                mensaje = "Nota agregada a la bitácora técnica.",
                ordenId = dto.OrdenId
            });
        }

        // ==========================================
        // FINALIZAR REPARACIÓN
        // ==========================================

        [HttpPut("/api/tecnico/finalizar")]
        [Authorize(Roles = RolesSistema.Tecnico)]
        public async Task<IActionResult> FinalizarReparacion(
            [FromBody] FinalizarReparacionDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var actorId = ObtenerUsuarioId();

            if (actorId is null)
            {
                return Unauthorized();
            }

            bool exito;

            try
            {
                exito = await _tecnicoService
                    .FinalizarReparacionAsync(
                        dto,
                        actorId,
                        HttpContext.RequestAborted);
            }
            catch (InvalidOperationException ex) when (ex.InnerException is null)
            {
                return Conflict(new { mensaje = ex.Message });
            }

            if (!exito)
            {
                return NotFound(
                    "La orden no está disponible para registrar el resultado.");
            }

            return Ok(new
            {
                mensaje = "Resultado técnico registrado. Orden marcada como LISTO.",
                ordenId = dto.OrdenId
            });
        }

        // ==========================================
        // SEGURIDAD Y CONCURRENCIA
        // ==========================================

        public override void OnActionExecuting(
            ActionExecutingContext context)
        {
            if (ObtenerUsuarioId() is null)
            {
                context.Result = Unauthorized();
            }
        }

        public override void OnActionExecuted(
            ActionExecutedContext context)
        {
            if (context.Exception is not
                DbUpdateConcurrencyException)
            {
                return;
            }

            context.ExceptionHandled = true;

            context.Result = Conflict(new
            {
                mensaje = "La orden cambió. Vuelva a cargarla antes de continuar."
            });
        }

        private bool TieneAccesoGlobal =>
            User.IsInRole(RolesSistema.Administrador) ||
            User.IsInRole(RolesSistema.Gerente);

        private string? TecnicoAsignado =>
            TieneAccesoGlobal
                ? null
                : ObtenerUsuarioId();

        private string? ObtenerUsuarioId()
        {
            var usuarioId = _userManager.GetUserId(User);

            return string.IsNullOrWhiteSpace(usuarioId)
                ? null
                : usuarioId;
        }
    }
}
