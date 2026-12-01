namespace SGAT.Application.DTOs.Proveedor
{
    public class ProveedorDto
    {
        public int IdProveedor { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Nit { get; set; } = string.Empty;

        public string? Contacto { get; set; }

        public string Telefono { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? Direccion { get; set; }

        public bool Activo { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}