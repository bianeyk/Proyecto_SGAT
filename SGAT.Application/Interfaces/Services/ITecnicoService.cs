using SGAT.Application.DTOs.Tecnico;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Application.Interfaces.Services
{
    public interface ITecnicoService
    {
        Task<IEnumerable<OrdenTecnicoResumenDto>> ObtenerOrdenesAsync(
            int? estadoId = null,
            string? tecnicoId = null,
            bool incluirDisponibles = false,
            CancellationToken cancellationToken = default);

        Task<DetalleOrdenTecnicoDto?> ObtenerDetalleOrdenAsync(
            int id,
            string? tecnicoId = null,
            CancellationToken cancellationToken = default);

        Task<bool> IniciarDiagnosticoAsync(
            IniciarDiagnosticoDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task LiberarOrdenAsync(
            CambioResponsableDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task ReevaluarOrdenAsync(
            ReevaluarOrdenDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task<bool> RegistrarDiagnosticoAsync(
            RegistrarDiagnosticoDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task<bool> AgregarNotaBitacoraAsync(
            AgregarNotaBitacoraDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task<bool> FinalizarReparacionAsync(
            FinalizarReparacionDto dto,
            string actorId,
            CancellationToken cancellationToken = default);
    }
}