namespace SGAT.Web.ViewModels.Proveedor
{
    public class ProveedorEstadoViewModel
    {
        public int IdProveedor { get; init; }

        public string Nombre { get; init; } = string.Empty;

        public bool Activo { get; init; }

        public bool SoloIcono { get; init; }

        public ProveedorFiltroViewModel Filtro { get; init; } = new();
    }
}