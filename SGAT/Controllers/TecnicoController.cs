
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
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

            if (!TieneAccesoGlobal)
            {
                // Un técnico solamente puede
                // asignarse órdenes a sí mismo.
                dto.TecnicoId = actorId;
            }
            else if (string.IsNullOrWhiteSpace(dto.TecnicoId))
            {
                return BadRequest(
                    "Debe seleccionar un técnico responsable.");
            }

            var responsable = await _userManager
                .FindByIdAsync(dto.TecnicoId);

            if (responsable is null || !responsable.Activo)
            {
                return BadRequest(
                    "El técnico especificado no existe o está inactivo.");
            }

            var esTecnico = await _userManager
                .IsInRoleAsync(
                    responsable,
                    RolesSistema.Tecnico);

            var esGerente = await _userManager
                .IsInRoleAsync(
                    responsable,
                    RolesSistema.Gerente);

            if (!esTecnico && !esGerente)
            {
                return BadRequest(
                    "El responsable no tiene un rol autorizado para realizar diagnósticos.");
            }

            var exito = await _tecnicoService
                .IniciarDiagnosticoAsync(
                    dto,
                    actorId,
                    TecnicoAsignado,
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

            var exito = await _tecnicoService
                .RegistrarDiagnosticoAsync(
                    dto,
                    actorId,
                    TecnicoAsignado,
                    HttpContext.RequestAborted);

            if (!exito)
            {
                return NotFound(
                    "La orden no está disponible para registrar el diagnóstico.");
            }

            return Ok(new
            {
                mensaje = "Diagnóstico técnico registrado satisfactoriamente.",
                ordenId = dto.OrdenId,
                nuevoEstado = dto.NuevoEstado
            });
        }

        // ==========================================
        // AGREGAR NOTA A BITÁCORA
        // ==========================================

        [HttpPost("/api/tecnico/bitacora")]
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
                    TecnicoAsignado,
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

            var exito = await _tecnicoService
                .FinalizarReparacionAsync(
                    dto,
                    actorId,
                    TecnicoAsignado,
                    HttpContext.RequestAborted);

            if (!exito)
            {
                return NotFound(
                    "La orden no está disponible para finalizar la reparación.");
            }

            return Ok(new
            {
                mensaje = "Reparación finalizada. Orden marcada como LISTO.",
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
