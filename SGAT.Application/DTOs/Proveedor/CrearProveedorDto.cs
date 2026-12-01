namespace SGAT.Application.DTOs.Proveedor
{
    public class CrearProveedorDto
    {
        public string Nombre { get; set; } = string.Empty;

        public string Nit { get; set; } = string.Empty;

        public string? Contacto { get; set; }

        public string Telefono { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? Direccion { get; set; }
    }
}