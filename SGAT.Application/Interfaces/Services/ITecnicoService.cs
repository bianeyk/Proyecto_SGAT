using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SGAT.Application.Interfaces.Services
{
    public interface ITecnicoService
    {
        Task<IEnumerable<OrdenTecnicoResumenDto>> ObtenerOrdenesAsync(EstadoOrden? estado = null, string? tecnicoId = null);
        Task<DetalleOrdenTecnicoDto?> ObtenerDetalleOrdenAsync(int id, string? tecnicoId = null);
        Task<bool> IniciarDiagnosticoAsync(IniciarDiagnosticoDto dto, string? tecnicoId = null, string? actorId = null);
        Task<bool> RegistrarDiagnosticoAsync(RegistrarDiagnosticoDto dto, string? tecnicoId = null, string? actorId = null);
        Task<bool> AgregarNotaBitacoraAsync(AgregarNotaBitacoraDto dto, string? tecnicoId = null, string? actorId = null);
        Task<bool> FinalizarReparacionAsync(FinalizarReparacionDto dto, string? tecnicoId = null, string? actorId = null);
    }
}
