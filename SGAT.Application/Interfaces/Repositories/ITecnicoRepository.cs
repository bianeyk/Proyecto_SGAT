using SGAT.Domain.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Application.Interfaces.Repositories
{
    public interface ITecnicoRepository
    {
        Task<IEnumerable<OrdenServicio>> GetOrdenesAsync(int? estadoId = null, string? tecnicoId = null, bool incluirDisponibles = false, CancellationToken cancellationToken = default);
        Task<OrdenServicio?> GetDetalleOrdenAsync(int ordenId, CancellationToken cancellationToken = default);
        Task<OrdenServicio?> GetOrdenParaActualizacionAsync(int ordenId, CancellationToken cancellationToken = default);
        Task<DiagnosticoTecnico?> GetDiagnosticoPorOrdenIdAsync(int ordenId, CancellationToken cancellationToken = default);
        Task AddDiagnosticoAsync(DiagnosticoTecnico diagnostico, CancellationToken cancellationToken = default);
        void UpdateDiagnostico(DiagnosticoTecnico diagnostico);
        Task AddBitacoraAsync(BitacoraTecnica bitacora, CancellationToken cancellationToken = default);
        Task AddHistorialAsync(HistorialServicio historial, CancellationToken cancellationToken = default);
        Task<bool> EsAtencionVigenteAsync(OrdenServicio orden, CancellationToken cancellationToken = default);
        // Técnico asignado en la garantía que usa esta orden. Null si la orden no atiende una garantía.
        Task<string?> GetTecnicoGarantiaAsync(int ordenId, CancellationToken cancellationToken = default);
        void UpdateOrden(OrdenServicio orden);
        Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
