namespace SGAT.Web.Middleware
{
    public sealed class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var headers = context.Response.Headers;

            // Protección contra MIME sniffing.
            headers["X-Content-Type-Options"] = "nosniff";

            // Protección contra Clickjacking.
            headers["X-Frame-Options"] = "DENY";

            // Control de información de navegación.
            headers["Referrer-Policy"] =
                "strict-origin-when-cross-origin";

            // Restringir permisos del navegador.
            headers["Permissions-Policy"] =
                "camera=(), microphone=(), geolocation=()";

            // Política de seguridad de contenido.
            headers["Content-Security-Policy"] =
                "default-src 'self'; " +
                "script-src 'self'; " +
                "style-src 'self'; " +
                "connect-src 'self'; " +
                "img-src 'self' data:; " +
                "font-src 'self'; " +
                "object-src 'none'; " +
                "base-uri 'self'; " +
                "form-action 'self'; " +
                "frame-ancestors 'none';";

            await _next(context);
        }
    }
}