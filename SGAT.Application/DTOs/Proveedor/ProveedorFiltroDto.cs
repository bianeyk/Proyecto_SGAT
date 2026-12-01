namespace SGAT.Application.DTOs.Proveedor
{
    public class ProveedorFiltroDto
    {
        public string? Termino { get; set; }

        public bool? Activo { get; set; }

        public int Pagina { get; set; } = 1;

        public int TamanoPagina { get; set; } = 25;
    }
}