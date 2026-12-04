using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Enums;
using System.Security.Claims;
using SGAT.Application.Validators;
using SGAT.Domain.Constants;

namespace SGAT.Web.Controllers
{
    [Authorize(Roles = RolesSistema.ModuloTecnico)]
    [AutoValidateAntiforgeryToken]
    [ApiController]
    [Route("api/[controller]")]
    public class TecnicoController : Controller
    {

        private readonly ITecnicoService _tecnicoService;
        private readonly IUsuarioService _usuarioService;

        public TecnicoController(ITecnicoService tecnicoService, IUsuarioService usuarioService)
        {
            _tecnicoService = tecnicoService;
            _usuarioService = usuarioService;
        }

        // ==========================================
        // VISTAS HTML (Panel del Taller Técnico)
        // ==========================================

        /// <summary>
        /// Vista principal del módulo técnico con tablero y gestión de órdenes
        /// GET /Tecnico
        /// </summary>
        [HttpGet("/Tecnico")]
        [HttpGet("/Tecnico/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Index()
        {
            var ordenes = await _tecnicoService.ObtenerOrdenesAsync(tecnicoId: TecnicoAsignado);
            return View(ordenes);
        }

        /// <summary>
        /// Vista de detalle técnico de la orden
        /// GET /Tecnico/Detalle/{id}
        /// </summary>
        [HttpGet("/Tecnico/Detalle/{id:int}")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Detalle(int id)
        {
            if (id <= 0) return NotFound();
            var detalle = await _tecnicoService.ObtenerDetalleOrdenAsync(id, TecnicoAsignado);
            if (detalle == null) return NotFound();
            return View(detalle);
        }

        // ==========================================
        // ENDPOINTS REST API
        // ==========================================

        /// <summary>
        /// 1. GET api/tecnico/ordenes
        /// Lista las órdenes asignadas o pendientes de revisión con filtros opcionales por estado o técnico.
        /// Los técnicos solo ven sus propias órdenes. Administradores y Gerentes pueden filtrar por cualquier técnico.
        /// </summary>
        [HttpGet("ordenes")]
        public async Task<IActionResult> ObtenerOrdenes([FromQuery] EstadoOrden? estado, [FromQuery] string? tecnicoId)
        {
            // Un técnico no puede consultar órdenes de otro técnico.
            var ordenes = await _tecnicoService.ObtenerOrdenesAsync(estado, TecnicoAsignado ?? tecnicoId);
            return Ok(ordenes);
        }

        /// <summary>
        /// 2. GET api/tecnico/ordenes/{id}
        /// Detalle técnico completo de un equipo y orden específica.
        /// </summary>
        [HttpGet("ordenes/{id:int}")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerDetalleOrden(int id)
        {
            if (id <= 0)
            {
                return BadRequest("El identificador de la orden debe ser un número entero positivo.");
            }

            var detalle = await _tecnicoService.ObtenerDetalleOrdenAsync(id, TecnicoAsignado);
            if (detalle == null)
            {
                return NotFound("La orden especificada no existe");
            }

            return Ok(detalle);
        }

        /// <summary>
        /// Endpoint complementario para iniciar diagnóstico y asignar técnico a la orden
        /// POST api/tecnico/iniciar-diagnostico
        /// </summary>
        [HttpPost("iniciar-diagnostico")]
        public async Task<IActionResult> IniciarDiagnostico([FromBody] IniciarDiagnosticoDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Los técnicos solo pueden asignarse a sí mismos.
            // Administradores y Gerentes pueden especificar cualquier técnico.
            var esTecnico = TecnicoAsignado != null;

            var usuarioId = ObtenerUsuarioId();

            if (usuarioId is null)
            {
                return Unauthorized();
            }

            if (esTecnico)
            {
                dto.TecnicoId = usuarioId;
            }
            else if (!IdentityIdValidator.EsValido(dto.TecnicoId))
            {
                return BadRequest(
                    "Debe seleccionar un técnico responsable.");
            }
            else
            {
                var responsable = await _usuarioService.ObtenerPorIdAsync(dto.TecnicoId);
                if (responsable is not { Activo: true }
                    || !responsable.Roles.Any(r => r is RolesSistema.Tecnico or RolesSistema.Gerente))
                    return BadRequest("El responsable debe tener acceso activo al módulo Técnico.");
            }

            var exito = await _tecnicoService.IniciarDiagnosticoAsync(dto, TecnicoAsignado, usuarioId);
            if (!exito)
            {
                return NotFound("La orden especificada no existe");
            }

            return Ok(new { mensaje = "Diagnóstico iniciado exitosamente y orden puesta en estado EnDiagnostico." });
        }

        /// <summary>
        /// 3. POST api/tecnico/diagnostico
        /// Registra o actualiza el diagnóstico técnico de una orden y cambia su estado automáticamente.
        /// </summary>
        [HttpPost("diagnostico")]
        public async Task<IActionResult> RegistrarDiagnostico([FromBody] RegistrarDiagnosticoDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var exito = await _tecnicoService.RegistrarDiagnosticoAsync(dto, TecnicoAsignado, ObtenerUsuarioId());
            if (!exito)
            {
                return NotFound("La orden especificada no existe");
            }

            return Ok(new
            {
                mensaje = "Diagnóstico técnico registrado satisfactoriamente.",
                ordenId = dto.OrdenId,
                nuevoEstado = dto.NuevoEstado.ToString()
            });
        }

        /// <summary>
        /// 4. POST api/tecnico/bitacora
        /// Agrega notas rápidas de avance a la orden sin cerrarla.
        /// </summary>
        [HttpPost("bitacora")]
        public async Task<IActionResult> AgregarNotaBitacora([FromBody] AgregarNotaBitacoraDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var exito = await _tecnicoService.AgregarNotaBitacoraAsync(dto, TecnicoAsignado, ObtenerUsuarioId());
            if (!exito)
            {
                return NotFound("La orden especificada no existe");
            }

            return StatusCode(201, new { mensaje = "Nota agregada a la bitácora técnica de la orden.", ordenId = dto.OrdenId });
        }

        /// <summary>
        /// 5. PUT api/tecnico/finalizar
        /// Cierra la reparación, calcula totales y marca el estado como Finalizado.
        /// </summary>
        [HttpPut("finalizar")]
        public async Task<IActionResult> FinalizarReparacion([FromBody] FinalizarReparacionDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var exito = await _tecnicoService.FinalizarReparacionAsync(dto, TecnicoAsignado, ObtenerUsuarioId());
            if (!exito)
            {
                return NotFound("La orden especificada no existe");
            }

            return Ok(new
            {
                mensaje = "Reparación finalizada con éxito. Orden marcada como Finalizado.",
                ordenId = dto.OrdenId
            });
        }
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (ObtenerUsuarioId() is null)
                context.Result = Unauthorized();
        }

        public override void OnActionExecuted(ActionExecutedContext context)
        {
            if (context.Exception is not DbUpdateConcurrencyException) return;
            context.ExceptionHandled = true;
            context.Result = Conflict("La orden cambió. Vuelva a cargarla antes de continuar.");
        }

        private string? TecnicoAsignado => User.IsInRole(RolesSistema.Gerente) ? null : ObtenerUsuarioId();

        private string? ObtenerUsuarioId()
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return IdentityIdValidator.EsValido(usuarioId)
                ? usuarioId
                : null;
        }
    }
}
