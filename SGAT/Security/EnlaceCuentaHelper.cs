using Microsoft.AspNetCore.Mvc;

namespace SGAT.Web.Security
{
    public static class EnlaceCuentaHelper
    {
        /// <summary>
        /// Construye un enlace absoluto HTTPS seguro a partir de AppSettings:BaseUrl para acciones de cuenta.
        /// </summary>
        public static string? GenerarEnlaceCuenta(
            IUrlHelper urlHelper,
            IConfiguration configuration,
            ILogger logger,
            string accion,
            string email,
            string token)
        {
            var baseUrl = configuration["AppSettings:BaseUrl"];

            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment) ||
                uri.AbsolutePath != "/")
            {
                logger.LogError(
                    "La configuración AppSettings:BaseUrl no es válida.");

                return null;
            }

            return urlHelper.Action(
                action: accion,
                controller: "Account",
                values: new
                {
                    email,
                    token
                },
                protocol: uri.Scheme,
                host: uri.Authority);
        }

        /// <summary>
        /// Construye el cuerpo de texto del correo de confirmación de cuenta.
        /// </summary>
        public static string ConstruirMensajeConfirmacion(
            string nombreCompleto,
            string enlace)
        {
            return $"""
                Hola {nombreCompleto},

                Se ha registrado tu cuenta en SGAT.

                Para confirmar tu correo electrónico, ingresa al siguiente enlace:

                {enlace}

                Si no reconoces esta cuenta, puedes ignorar este mensaje.

                Saludos,
                Equipo SGAT
                """;
        }
    }
}
