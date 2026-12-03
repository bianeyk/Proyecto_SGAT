using SGAT.Application.DTOs.Tecnico;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Application.Interfaces.Services
{
    public interface ITecnicoService
    {
        Task<IEnumerable<OrdenTecnicoResumenDto>> ObtenerOrdenesAsync(int? estadoId = null, string? tecnicoId = null, CancellationToken cancellationToken = default);
        Task<DetalleOrdenTecnicoDto?> ObtenerDetalleOrdenAsync(int id, CancellationToken cancellationToken = default);
        Task<bool> IniciarDiagnosticoAsync(IniciarDiagnosticoDto dto, CancellationToken cancellationToken = default);
        Task<bool> RegistrarDiagnosticoAsync(RegistrarDiagnosticoDto dto, string? usuarioId = null, CancellationToken cancellationToken = default);
        Task<bool> AgregarNotaBitacoraAsync(AgregarNotaBitacoraDto dto, string? usuarioId = null, CancellationToken cancellationToken = default);
        Task<bool> FinalizarReparacionAsync(FinalizarReparacionDto dto, string? usuarioId = null, CancellationToken cancellationToken = default);
    }
}
