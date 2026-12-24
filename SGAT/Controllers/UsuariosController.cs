using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Usuario;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.ViewModels.Usuario;
using SGAT.Application.DTOs.Paginacion;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Web.Security;
using SGAT.Application.Validators;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Application.DTOs.Rol;


namespace SGAT.Web.Controllers
{
    [Authorize(Roles = RolesSistema.Administrador)]
    public class UsuariosController : Controller
    {
        //Inyectar dependencias
        private readonly IUsuarioService _usuarioService;
        private readonly IRolService _rolService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UsuariosController> _logger;

        public UsuariosController(
            IUsuarioService usuarioService,
            IRolService rolService,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<UsuariosController> logger)
        {
            _usuarioService = usuarioService;
            _rolService = rolService;
            _userManager = userManager;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }
        //Get Index
        [HttpGet]
        [EnableRateLimiting(RateLimitPolicies.Search)]
        public async Task<IActionResult> Index([FromQuery] UsuarioFiltroDto filtro)
        {
            // 1. Validar el Model Binding.
            if (!ModelState.IsValid)
            {
                return BadRequest("Los parámetros de búsqueda no son válidos.");
            }

            // 2. Establecer límites de paginación.
            filtro.Pagina = PaginacionHelper.NormalizarPagina(filtro.Pagina);

            filtro.TamanoPagina = PaginacionHelper.NormalizarTamano(filtro.TamanoPagina);

            // 3. Preparar el ViewModel.
            var vm = new UsuarioIndexViewModel
            {
                Filtro = filtro,
                RolesDisponibles = await _rolService.ObtenerTodosAsync()
            };

            try
            {
                // 4. Consultar los usuarios paginados.
                vm.Resultado = await _usuarioService
                    .ObtenerPaginadosAsync(filtro);

                // 5. Corregir páginas fuera del rango disponible.
                if (filtro.Pagina > vm.TotalPaginas)
                {
                    filtro.Pagina = vm.TotalPaginas;

                    vm.Resultado = await _usuarioService
                        .ObtenerPaginadosAsync(filtro);
                }
            }
            catch (ArgumentException ex)
            {
                // 6. Mostrar errores de búsqueda.
                ModelState.AddModelError(string.Empty, ex.Message);

                vm.Resultado = new PagedResult<UsuarioListDto>();
            }

            // 7. Enviar el ViewModel a la vista.
            return View(vm);
        }

        //Get Details
        [HttpGet]
        public async Task<IActionResult> Details([FromRoute] string id)
        {
            if (!IdentityIdValidator.EsValido(id))
            {
                return BadRequest("El identificador no es válido.");
            }

            var usuario = await _usuarioService.ObtenerPorIdAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        //Metodo GET Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new UsuarioCreateViewModel
            {
                RolesDisponibles =
                    await ObtenerRolesAsignablesAsync()
            };

            return View(vm);
        }

        //Create POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromForm] UsuarioCreateViewModel vm)
        {
            // 1. Validar los datos del formulario.
            if (!ModelState.IsValid)
            {
                vm.RolesDisponibles =
                    await ObtenerRolesAsignablesAsync();

                return View(vm);
            }

            // 2. Mapear ViewModel a DTO.
            var dto = new UsuarioCreateDto
            {
                NombreCompleto = vm.NombreCompleto,
                Email = vm.Email,
                Password = vm.Password,
                ConfirmPassword = vm.ConfirmPassword,
                Rol = vm.Rol
            };

            // 3. Llamar al servicio.
            var resultado = await _usuarioService.CrearAsync(dto);

            // 4. Gestionar errores del servicio.
            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                vm.RolesDisponibles =
                    await ObtenerRolesAsignablesAsync();

                return View(vm);
            }

            // 5. Enviar correo de confirmación y confirmar la operación.
            var correoEnviado = await EnviarCorreoConfirmacionAsync(dto.Email);

            TempData["Success"] = correoEnviado
                ? "Usuario creado correctamente. Se envió un correo de confirmación."
                : "Usuario creado correctamente. No se pudo enviar el correo de confirmación; puede solicitarlo desde el inicio de sesión.";

            return RedirectToAction(nameof(Index));
        }

        //GET Edit
        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] string id)
        {
            // 1. Validar identificador.
            if (!IdentityIdValidator.EsValido(id))
            {
                return BadRequest();
            }

            // 2. Obtener usuario.
            var usuario =
                await _usuarioService.ObtenerPorIdAsync(id);

            if (usuario is null)
            {
                return NotFound();
            }

            // 3. Mapear DTO a ViewModel.
            var vm = new UsuarioEditViewModel
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Activo = usuario.Activo,
                Rol = usuario.Roles.FirstOrDefault()
                    ?? string.Empty,

                RolesDisponibles =
                    await ObtenerRolesAsignablesAsync()
            };

            // 4. Mostrar formulario.
            return View(vm);
        }

        //POST Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] string id,[FromForm] UsuarioEditViewModel vm)
        {
            // 1. Validar identificadores.
            if (vm is null ||
                !IdentityIdValidator.EsValido(id) ||
                !IdentityIdValidator.EsValido(vm.Id) ||
                !string.Equals(
                    id,
                    vm.Id,
                    StringComparison.Ordinal))
            {
                return BadRequest();
            }

            // 2. Validar datos del formulario.
            if (!ModelState.IsValid)
            {
                vm.RolesDisponibles =
                    await ObtenerRolesAsignablesAsync();

                return View(vm);
            }

            // 3. Mapear ViewModel a DTO.
            var dto = new UsuarioEditDto
            {
                Id = id,
                NombreCompleto = vm.NombreCompleto,
                Activo = vm.Activo,
                Rol = vm.Rol
            };

            // 4. Llamar al servicio.
            var resultado =
                await _usuarioService.ActualizarAsync(dto);

            // 5. Gestionar errores del servicio.
            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                vm.RolesDisponibles =
                    await ObtenerRolesAsignablesAsync();

                return View(vm);
            }

            // 6. Confirmar la operación.
            TempData["Success"] = "Usuario actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        //POST Usuarios/Inactivar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Inactivar([FromRoute] string id)
        {
            if (!IdentityIdValidator.EsValido(id))
            {
                return BadRequest("El identificador no es válido.");
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }
            var resultado = await _usuarioService.InactivarAsync(id);

            if (!resultado.Succeeded)
            {
                TempData["Error"] = string.Join(", ", resultado.Errors.Select(e => e.Description));
            }
            else
            {
                TempData["Success"] = "Usuario inactivado correctamente.";
            }

            return RedirectToAction(nameof(Index));
        }

        //POST Activar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activar([FromRoute] string id)
        {
            if (!IdentityIdValidator.EsValido(id))
            {
                return BadRequest("El identificador no es válido.");
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }
            var resultado = await _usuarioService.ActivarAsync(id);

            if (!resultado.Succeeded)
            {
                TempData["Error"] = string.Join(", ", resultado.Errors.Select(e => e.Description));
            }
            else
            {
                TempData["Success"] = "Usuario activado correctamente.";
            }

            return RedirectToAction(nameof(Index));
        }
        private async Task<IReadOnlyList<RolDto>>ObtenerRolesAsignablesAsync()
        {
            return (await _rolService.ObtenerTodosAsync())
                .Where(r => r.Activo &&
                    RolesSistema.EsRolPermitido(r.Nombre))
                .ToList();
        }

        private async Task<bool> EnviarCorreoConfirmacionAsync(string email)
        {
            try
            {
                var usuario = await _userManager.FindByEmailAsync(email.Trim());

                if (usuario is null || string.IsNullOrWhiteSpace(usuario.Email))
                {
                    return false;
                }

                var token = await _userManager.GenerateEmailConfirmationTokenAsync(usuario);

                var enlace = EnlaceCuentaHelper.GenerarEnlaceCuenta(
                    Url,
                    _configuration,
                    _logger,
                    "ConfirmEmail",
                    usuario.Email,
                    token);

                if (string.IsNullOrWhiteSpace(enlace))
                {
                    return false;
                }

                var mensaje = EnlaceCuentaHelper.ConstruirMensajeConfirmacion(
                    usuario.NombreCompleto,
                    enlace);

                await _emailService.EnviarCorreoAsync(
                    usuario.Email,
                    "Confirmar correo electrónico - SGAT",
                    mensaje);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error al enviar el correo de confirmación para {Email}.",
                    email);

                return false;
            }
        }
    }
}
