using SGAT.Application.DTOs.Tecnico;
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
        Task<IntervencionOrdenDto> ConsultarIntervencionAsync(int ordenId, string notaInicial, CancellationToken cancellationToken = default);
        void RemoveDiagnostico(DiagnosticoTecnico diagnostico);
        // Quién escribió el diagnóstico actual: el último registro de versión o, en datos anteriores, el historial.
        Task<AutoriaDiagnosticoDto?> ObtenerAutoriaDiagnosticoAsync(int ordenId, string evento, string notaInicial, string notaDiagnostico, CancellationToken cancellationToken = default);
        Task<bool> TieneRegistroAsync(int ordenId, string evento, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<RegistroTallerDto>> ConsultarRegistrosAsync(int ordenId, string evento, CancellationToken cancellationToken = default);
        Task<IReadOnlyDictionary<string, string>> ObtenerNombresAsync(IReadOnlyCollection<string> usuarios, CancellationToken cancellationToken = default);
        void AddAuditoria(Auditoria registro);
        void UpdateOrden(OrdenServicio orden);
        Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
