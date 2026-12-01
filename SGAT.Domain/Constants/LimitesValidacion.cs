namespace SGAT.Domain.Constants
{
    public static class LimitesValidacion
    {
        // Usuarios
        public const int NombreUsuarioMaximo = 100;
        public const int EmailMaximo = 256;

        // Roles
        public const int NombreRolMaximo = 50;

        // Identificadores de Identity
        public const int IdentityIdMaximo = 450;

        // Tokens de recuperación
        public const int TokenRecuperacionMaximo = 2048;

        // Contraseñas
        public const int PasswordMinimo = 8;
        public const int PasswordMaximo = 100;

        // Límites del módulo Proveedores.
        public const int NombreProveedorMaximo = 150;
        public const int NitProveedorMaximo = 50;
        public const int ContactoProveedorMaximo = 150;
        public const int TelefonoProveedorMaximo = 20;
        public const int EmailProveedorMaximo = 150;
        public const int DireccionProveedorMaximo = 255;
    }
}