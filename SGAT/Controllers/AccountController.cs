using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using SGAT.Web.ViewModels.Account;
using SGAT.Web.Security;
using SGAT.Web.ModelBinding;
using SGAT.Domain.Constants;


namespace SGAT.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<AccountController> _logger;
        private readonly IConfiguration _configuration;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IEmailService emailService,
            ILogger<AccountController> logger,
            IConfiguration configuration)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _emailService = emailService;
            _logger = logger;
            _configuration = configuration;
        }
        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(bool inactiva = false,bool permisos = false)
        {
            if (inactiva)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Tu cuenta está inactivada. Comunícate con el administrador.");
            }
            else if (permisos)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Tus permisos han cambiado. Inicia sesión nuevamente.");
            }

            return View(new LoginViewModel());
        }
        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.Login)]
        public async Task<IActionResult> Login([FromForm] LoginViewModel model)
        {
            // 1. Validar los datos del formulario.
            if (!ModelState.IsValid)
            {
                model.Password = string.Empty;

                return View(model);
            }

            // 2. Buscar al usuario.
            var usuario = await _userManager.FindByNameAsync(
                model.UserName);

            if (usuario is null)
            {
                return LoginInvalido(model);
            }

            // 3. Verificar la contraseña sin iniciar sesión.
            var resultado = await _signInManager
                .CheckPasswordSignInAsync(
                    usuario,
                    model.Password,
                    lockoutOnFailure: true);

            // 4. Comprobar el resultado de autenticación.
            if (!resultado.Succeeded)
            {
                if (resultado.IsNotAllowed && !usuario.EmailConfirmed)
                {
                    return LoginCorreoNoConfirmado(model);
                }

                return LoginInvalido(model);
            }

            // 5. Comprobar que el usuario esté activo.
            if (!usuario.Activo)
            {
                return LoginInvalido(model);
            }

            // 6. Obtener los roles asignados.
            var roles = await _userManager.GetRolesAsync(usuario);

            if (roles.Count != 1)
            {
                return LoginInvalido(model);
            }

            var nombreRol = roles[0];

            // 7. Comprobar que el rol esté permitido.
            if (!RolesSistema.EsRolPermitido(nombreRol))
            {
                return LoginInvalido(model);
            }

            // 8. Comprobar que el rol exista y esté activo.
            var rol = await _roleManager.FindByNameAsync(nombreRol);

            if (rol is null || !rol.Activo)
            {
                return LoginInvalido(model);
            }

            // 9. Iniciar sesión.
            await _signInManager.SignInAsync(
                usuario,
                model.RememberMe);

            // 10. Redireccionar según el rol.
            return nombreRol switch
            {
                RolesSistema.Administrador =>
                    RedirectToAction("Index", "Usuarios"),

                RolesSistema.Gerente =>
                    RedirectToAction("Index", "Clientes"),

                RolesSistema.Tecnico =>
                    RedirectToAction("Index", "Clientes"),

                _ => RedirectToAction(nameof(AccessDenied))
            };
        }

        private IActionResult LoginInvalido(LoginViewModel model)
        {
            // Limpiar la contraseña del ViewModel.
            model.Password = string.Empty;

            // Eliminar el valor recibido de ModelState.
            ModelState.Remove(nameof(LoginViewModel.Password));

            // Mostrar un mensaje genérico.
            ModelState.AddModelError(
                string.Empty,
                "Usuario o contraseña incorrectos.");

            return View(nameof(Login), model);
        }

        private IActionResult LoginCorreoNoConfirmado(LoginViewModel model)
        {
            model.Password = string.Empty;
            ModelState.Remove(nameof(LoginViewModel.Password));

            ModelState.AddModelError(
                string.Empty,
                "Debes confirmar tu correo electrónico antes de iniciar sesión.");

            ViewData["MostrarReenviarConfirmacion"] = true;

            return View(nameof(Login), model);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            //cierra la sesión de Identity y elimina la cookie de autenticación correspondiente
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login", "Account");
        }
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: /Account/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // Post: /Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.ForgotPassword)]
        public async Task<IActionResult> ForgotPassword([FromForm] ForgotPasswordViewModel model)
        {
            // 1. Validar el formulario.
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 2. Buscar al usuario por correo.
            var email = model.Email.Trim();

            var usuario = await _userManager.FindByEmailAsync(email);

            // 3. Comprobar el estado del usuario.
            if (usuario is null ||
                !usuario.Activo ||
                string.IsNullOrWhiteSpace(usuario.Email))
            {
                return RedirectToAction(
                    nameof(ForgotPasswordConfirmation));
            }

            try
            {
                // 4. Generar el token mediante Identity.
                var token = await _userManager
                    .GeneratePasswordResetTokenAsync(usuario);

                // 5. Generar el enlace seguro.
                var enlace = GenerarEnlaceRecuperacion(
                    usuario.Email,
                    token);

                if (string.IsNullOrWhiteSpace(enlace))
                {
                    return RedirectToAction(
                        nameof(ForgotPasswordConfirmation));
                }

                // 6. Construir el mensaje.
                var mensaje = $"""
            Hola {usuario.NombreCompleto},

            Hemos recibido una solicitud para restablecer
            tu contraseña de SGAT.

            Para establecer una nueva contraseña,
            ingresa al siguiente enlace:

            {enlace}

            Si no solicitaste este cambio,
            puedes ignorar este mensaje.

            Saludos,
            Equipo SGAT
            """;

                // 7. Enviar el correo.
                await _emailService.EnviarCorreoAsync(
                    usuario.Email,
                    "Restablecer contraseña - SGAT",
                    mensaje);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error al procesar la recuperación de contraseña.");
            }

            // 8. Mostrar siempre una confirmación genérica.
            return RedirectToAction(
                nameof(ForgotPasswordConfirmation));
        }

        //confirma que se procesó la solicitud de recuperación
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // GET: /Account/ResetPassword
        [HttpGet]
        [ResponseCache( Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        [EnableRateLimiting(RateLimitPolicies.ResetPassword)]
        public async Task<IActionResult> ResetPassword([FromQuery] string? email,[FromQuery, PreserveString] string? token)
        {
            // Evitar compartir la URL de recuperación.
            Response.Headers["Referrer-Policy"] = "no-referrer";

            // 1. Validar los parámetros recibidos.
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                return EnlaceRecuperacionInvalido();
            }

            // 2. Validar longitud y formato.
            if (email.Length > LimitesValidacion.EmailMaximo ||
                token.Length > LimitesValidacion.TokenRecuperacionMaximo ||
                !new EmailAddressAttribute().IsValid(email))
            {
                return EnlaceRecuperacionInvalido();
            }

            // 3. Buscar al usuario.
            var usuario = await _userManager.FindByEmailAsync(email);

            // 4. Verificar el estado del usuario.
            if (usuario is null || !usuario.Activo)
            {
                return EnlaceRecuperacionInvalido();
            }

            // 5. Verificar el token mediante Identity.
            var tokenValido = await _userManager.VerifyUserTokenAsync(
                usuario,
                _userManager.Options.Tokens.PasswordResetTokenProvider,
                UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
                token);

            if (!tokenValido)
            {
                return EnlaceRecuperacionInvalido();
            }

            // 6. Construir el ViewModel.
            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        //confirma que se procesó la solicitud de restablecimiento de contraseña
        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // POST: /Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.ResetPassword)]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public async Task<IActionResult> ResetPassword([FromForm] ResetPasswordViewModel model)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";

            // 1. Validar los datos recibidos.
            if (!ModelState.IsValid)
            {
                return VistaResetPasswordConErrores(model);
            }

            // 2. Buscar al usuario.
            var usuario = await _userManager.FindByEmailAsync(
                model.Email.Trim());

            // 3. Verificar el estado del usuario.
            if (usuario is null || !usuario.Activo)
            {
                return EnlaceRecuperacionInvalido();
            }

            // 4. Restablecer la contraseña mediante Identity.
            var resultado = await _userManager.ResetPasswordAsync(
                usuario,
                model.Token,
                model.NewPassword);

            // 5. Procesar los errores.
            if (!resultado.Succeeded)
            {
                if (resultado.Errors.Any(e => e.Code == "InvalidToken"))
                {
                    return EnlaceRecuperacionInvalido();
                }

                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        ObtenerMensajeErrorPassword(error.Code));
                }

                return VistaResetPasswordConErrores(model);
            }

            // 6. Mostrar la confirmación.
            return RedirectToAction(
                nameof(ResetPasswordConfirmation));
        }

        // GET: /Account/CambiarPassword desde la cuenta del usuario.
        [HttpGet]
        [Authorize]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public IActionResult CambiarPassword()
        {
            return View(new CambiarPasswordViewModel());
        }

        // POST: /Account/CambiarPassword desde la cuenta del usuario.
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.CambiarPassword)]
        [ResponseCache(Duration = 0,Location = ResponseCacheLocation.None,NoStore = true)]
        public async Task<IActionResult> CambiarPassword([FromForm] CambiarPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return VistaCambiarPasswordConErrores(model);
            }

            var usuario = await _userManager.GetUserAsync(User);

            if (usuario is null || !usuario.Activo)
            {
                await _signInManager.SignOutAsync();

                return RedirectToAction(nameof(Login));
            }

            var resultado = await _userManager.ChangePasswordAsync(
                usuario,
                model.PasswordActual,
                model.NuevaPassword);

            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        ObtenerMensajeErrorPassword(error.Code));
                }

                return VistaCambiarPasswordConErrores(model);
            }

            await _signInManager.SignOutAsync();

            TempData["Success"] =
                "Tu contraseña se cambió correctamente. " +
                "Inicia sesión con tu nueva contraseña.";

            return RedirectToAction(nameof(Login));
        }

        // GET: /Account/ConfirmEmail
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> ConfirmEmail(
            [FromQuery] string? email,
            [FromQuery, PreserveString] string? token)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token) ||
                email.Length > LimitesValidacion.EmailMaximo ||
                token.Length > LimitesValidacion.TokenRecuperacionMaximo ||
                !new EmailAddressAttribute().IsValid(email))
            {
                return VistaConfirmacionCorreo(false, "El enlace de confirmación no es válido o ha expirado.");
            }

            var usuario = await _userManager.FindByEmailAsync(email.Trim());

            if (usuario is null || !usuario.Activo)
            {
                return VistaConfirmacionCorreo(false, "El enlace de confirmación no es válido o ha expirado.");
            }

            if (usuario.EmailConfirmed)
            {
                return VistaConfirmacionCorreo(true, "Tu correo electrónico ya estaba confirmado. Ya puedes iniciar sesión.");
            }

            var resultado = await _userManager.ConfirmEmailAsync(usuario, token);

            if (!resultado.Succeeded)
            {
                return VistaConfirmacionCorreo(false, "El enlace de confirmación no es válido o ha expirado.");
            }

            return VistaConfirmacionCorreo(true, "¡Tu correo electrónico ha sido confirmado correctamente! Ya puedes iniciar sesión.");
        }

        // GET: /Account/ResendEmailConfirmation
        [HttpGet]
        public IActionResult ResendEmailConfirmation()
        {
            return View(new ResendEmailConfirmationViewModel());
        }

        // POST: /Account/ResendEmailConfirmation
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.ForgotPassword)]
        public async Task<IActionResult> ResendEmailConfirmation(
            [FromForm] ResendEmailConfirmationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var usuario = await _userManager.FindByEmailAsync(email);

            if (usuario is null ||
                !usuario.Activo ||
                string.IsNullOrWhiteSpace(usuario.Email) ||
                usuario.EmailConfirmed)
            {
                return RedirectToAction(nameof(ResendEmailConfirmationSent));
            }

            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(usuario);

                var enlace = EnlaceCuentaHelper.GenerarEnlaceCuenta(
                    Url,
                    _configuration,
                    _logger,
                    nameof(ConfirmEmail),
                    usuario.Email,
                    token);

                if (string.IsNullOrWhiteSpace(enlace))
                {
                    return RedirectToAction(nameof(ResendEmailConfirmationSent));
                }

                var mensaje = EnlaceCuentaHelper.ConstruirMensajeConfirmacion(
                    usuario.NombreCompleto,
                    enlace);

                await _emailService.EnviarCorreoAsync(
                    usuario.Email,
                    "Confirmar correo electrónico - SGAT",
                    mensaje);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error al reenviar el correo de confirmación.");
            }

            return RedirectToAction(nameof(ResendEmailConfirmationSent));
        }

        // GET: /Account/ResendEmailConfirmationSent
        [HttpGet]
        public IActionResult ResendEmailConfirmationSent()
        {
            return View();
        }

        private IActionResult VistaConfirmacionCorreo(bool confirmado, string mensaje)
        {
            ViewBag.Confirmado = confirmado;
            ViewBag.Mensaje = mensaje;
            return View(nameof(ConfirmEmail));
        }

        // Genera un enlace de recuperación de contraseña válido y seguro.
        private string? GenerarEnlaceRecuperacion(string email,string token)
        {
            return EnlaceCuentaHelper.GenerarEnlaceCuenta(
                Url,
                _configuration,
                _logger,
                nameof(ResetPassword),
                email,
                token);
        }

        // Muestra un mensaje de error cuando el enlace de recuperación no es válido o ha expirado.
        private IActionResult EnlaceRecuperacionInvalido()
        {
            TempData["Error"] =
                "El enlace de recuperación no es válido o ha expirado.";

            return RedirectToAction(nameof(ForgotPassword));
        }

        // Muestra la vista de restablecimiento de contraseña con los campos de contraseña vacíos y los errores de validación.
        private IActionResult VistaResetPasswordConErrores(ResetPasswordViewModel model)
        {
            model.NewPassword = string.Empty;
            model.ConfirmPassword = string.Empty;

            ModelState.SetModelValue(
                nameof(ResetPasswordViewModel.NewPassword),
                string.Empty,
                string.Empty);

            ModelState.SetModelValue(
                nameof(ResetPasswordViewModel.ConfirmPassword),
                string.Empty,
                string.Empty);

            return View(nameof(ResetPassword), model);
        }
        private string ObtenerMensajeErrorPassword(string codigo)
        {
            return codigo switch
            {
                "PasswordMismatch" =>"La contraseña actual es incorrecta.",

                "PasswordTooShort" =>$"La contraseña debe tener al menos " +$"{_userManager.Options.Password.RequiredLength} caracteres.",

                "PasswordRequiresDigit" =>"La contraseña debe contener al menos un número.",

                "PasswordRequiresUpper" =>"La contraseña debe contener al menos una mayúscula.",

                "PasswordRequiresLower" =>"La contraseña debe contener al menos una minúscula.",

                "PasswordRequiresNonAlphanumeric" =>"La contraseña debe contener al menos un carácter especial.",

                "PasswordRequiresUniqueChars" =>
                    $"La contraseña debe contener al menos " + $"{_userManager.Options.Password.RequiredUniqueChars} caracteres diferentes.",

                "ConcurrencyFailure" =>"La información fue modificada. Intenta nuevamente.",

                _ =>"No fue posible actualizar la contraseña."
            };
        }

        // Muestra la vista de cambio de contraseña con los campos de contraseña vacíos y los errores de validación.
        private IActionResult VistaCambiarPasswordConErrores(CambiarPasswordViewModel model)
        {
            model.PasswordActual = string.Empty;
            model.NuevaPassword = string.Empty;
            model.ConfirmarPassword = string.Empty;

            ModelState.SetModelValue(
                nameof(CambiarPasswordViewModel.PasswordActual),
                string.Empty,
                string.Empty);

            ModelState.SetModelValue(
                nameof(CambiarPasswordViewModel.NuevaPassword),
                string.Empty,
                string.Empty);

            ModelState.SetModelValue(
                nameof(CambiarPasswordViewModel.ConfirmarPassword),
                string.Empty,
                string.Empty);

            return View(nameof(CambiarPassword), model);
        }
    }
}
