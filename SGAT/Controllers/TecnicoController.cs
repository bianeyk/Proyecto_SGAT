using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace SGAT.Web.Controllers
{
    [Authorize]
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
            var ordenes = await _tecnicoService.ObtenerOrdenesAsync(cancellationToken: HttpContext.RequestAborted);
            return View(ordenes);
        }

        /// <summary>
        /// Vista de detalle técnico de la orden
        /// GET /Tecnico/Detalle/{id}
        /// </summary>
        [HttpGet("/Tecnico/Detalle/{id:int}")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Detalle([Range(1, int.MaxValue)] int id)
        {
            if (!ModelState.IsValid)
            {
                return NotFound();
            }

            var detalle = await _tecnicoService.ObtenerDetalleOrdenAsync(id, HttpContext.RequestAborted);
            if (detalle is null)
            {
                return NotFound();
            }

            return View(detalle);
        }

        // ==========================================
        // ENDPOINTS REST API
        // ==========================================

        /// <summary>
        /// 1. GET api/tecnico/ordenes
        /// Lista las órdenes con filtros opcionales por estado o técnico.
        /// </summary>
        [HttpGet("/api/tecnico/ordenes")]
        public async Task<IActionResult> ObtenerOrdenes(
            [FromQuery, Range(1, int.MaxValue, ErrorMessage = "El estado debe ser un número entero positivo.")] int? estadoId,
            [FromQuery, StringLength(450, ErrorMessage = "El ID del técnico no puede superar los 450 caracteres.")] string? tecnicoId)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var ordenes = await _tecnicoService.ObtenerOrdenesAsync(estadoId, tecnicoId, HttpContext.RequestAborted);
            return Ok(ordenes);
        }

        /// <summary>
        /// 2. GET api/tecnico/ordenes/{id}
        /// Detalle técnico completo de un equipo y orden específica.
        /// </summary>
        [HttpGet("/api/tecnico/ordenes/{id:int}")]
        [HttpGet("/api/tecnico/{id:int}")]
        public async Task<IActionResult> ObtenerDetalleOrden(
            [Range(1, int.MaxValue, ErrorMessage = "El identificador de la orden debe ser un número entero positivo.")] int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var detalle = await _tecnicoService.ObtenerDetalleOrdenAsync(id, HttpContext.RequestAborted);
            if (detalle is null)
            {
                return NotFound("La orden especificada no existe.");
            }

            return Ok(detalle);
        }

        /// <summary>
        /// Endpoint complementario para iniciar diagnóstico y asignar técnico a la orden
        /// POST api/tecnico/iniciar-diagnostico
        /// </summary>
        [HttpPost("/api/tecnico/iniciar-diagnostico")]
        public async Task<IActionResult> IniciarDiagnostico([FromBody] IniciarDiagnosticoDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(dto.TecnicoId))
            {
                dto.TecnicoId = usuarioId;
            }
            else
            {
                var tecnico = await _userManager.FindByIdAsync(dto.TecnicoId);
                if (tecnico is null || !tecnico.Activo)
                {
                    return BadRequest("El técnico especificado no existe o está inactivo.");
                }
            }

            var exito = await _tecnicoService.IniciarDiagnosticoAsync(dto, HttpContext.RequestAborted);
            if (!exito)
            {
                return NotFound("La orden especificada no existe o ya se encuentra cerrada.");
            }

            return Ok(new { mensaje = "Diagnóstico iniciado exitosamente y orden puesta en estado DIAGNOSTICO." });
        }

        /// <summary>
        /// 3. POST api/tecnico/diagnostico
        /// Registra o actualiza el diagnóstico técnico de una orden y cambia su estado automáticamente.
        /// </summary>
        [HttpPost("/api/tecnico/diagnostico")]
        public async Task<IActionResult> RegistrarDiagnostico([FromBody] RegistrarDiagnosticoDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var exito = await _tecnicoService.RegistrarDiagnosticoAsync(dto, usuarioId, HttpContext.RequestAborted);
            if (!exito)
            {
                return NotFound("La orden especificada no existe o ya se encuentra cerrada.");
            }

            return Ok(new
            {
                mensaje = "Diagnóstico técnico registrado satisfactoriamente.",
                ordenId = dto.OrdenId,
                nuevoEstado = dto.NuevoEstado
            });
        }

        /// <summary>
        /// 4. POST api/tecnico/bitacora
        /// Agrega notas rápidas de avance a la orden sin cerrarla.
        /// </summary>
        [HttpPost("/api/tecnico/bitacora")]
        public async Task<IActionResult> AgregarNotaBitacora([FromBody] AgregarNotaBitacoraDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var exito = await _tecnicoService.AgregarNotaBitacoraAsync(dto, usuarioId, HttpContext.RequestAborted);
            if (!exito)
            {
                return NotFound("La orden especificada no existe o ya se encuentra cerrada.");
            }

            return StatusCode(201, new { mensaje = "Nota agregada a la bitácora técnica de la orden.", ordenId = dto.OrdenId });
        }

        /// <summary>
        /// 5. PUT api/tecnico/finalizar
        /// Cierra la reparación, calcula totales y marca el estado como LISTO.
        /// </summary>
        [HttpPut("/api/tecnico/finalizar")]
        public async Task<IActionResult> FinalizarReparacion([FromBody] FinalizarReparacionDto? dto)
        {
            if (dto is null || !ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var exito = await _tecnicoService.FinalizarReparacionAsync(dto, usuarioId, HttpContext.RequestAborted);
            if (!exito)
            {
                return NotFound("La orden especificada no existe o ya se encuentra cerrada.");
            }

            return Ok(new
            {
                mensaje = "Reparación finalizada con éxito. Orden marcada como LISTO.",
                ordenId = dto.OrdenId,
                costoFinal = dto.CostoFinal
            });
        }
    }
}
