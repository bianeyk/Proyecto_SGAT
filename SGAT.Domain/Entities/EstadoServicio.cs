namespace SGAT.Domain.Entities
{
    public class EstadoServicio
    {
        public int IdEstadoServicio { get; set; }

        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }

        public ICollection<Equipo> Equipos { get; set; } = new List<Equipo>();

        public ICollection<OrdenServicio> OrdenesServicio { get; set; } = new List<OrdenServicio>();

        public ICollection<HistorialServicio> HistorialesServicio { get; set; } = new List<HistorialServicio>();
    }
}