using SGAT.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SGAT.Application.Interfaces.Repositories
{
    public interface ITecnicoRepository
    {
        Task<IEnumerable<OrdenServicio>> GetOrdenesAsync(int? estadoId = null, string? tecnicoId = null);
        Task<OrdenServicio?> GetDetalleOrdenAsync(int ordenId);
        Task<DiagnosticoTecnico?> GetDiagnosticoPorOrdenIdAsync(int ordenId);
        Task AddDiagnosticoAsync(DiagnosticoTecnico diagnostico);
        void UpdateDiagnostico(DiagnosticoTecnico diagnostico);
        Task AddBitacoraAsync(BitacoraTecnica bitacora);
        Task AddHistorialAsync(HistorialServicio historial);
        void UpdateOrden(OrdenServicio orden);
        Task<bool> SaveChangesAsync();
    }
}
