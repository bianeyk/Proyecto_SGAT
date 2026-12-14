using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Servicio;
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

        // Productos con unidades disponibles. Nunca incluye el costo de compra.
        Task<IReadOnlyList<RepuestoDisponibleDto>> BuscarRepuestosAsync(
            string? termino,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<UnidadDisponibleDto>> UnidadesDeRepuestoAsync(
            int idProducto,
            CancellationToken cancellationToken = default);

        Task ReservarRepuestoAsync(
            ReservarRepuestoDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task CambiarRepuestoAsync(
            CambiarRepuestoDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task AgregarServicioAsync(
            AgregarServicioOrdenDto dto,
            string actorId,
            CancellationToken cancellationToken = default);

        Task QuitarServicioAsync(
            QuitarServicioOrdenDto dto,
            string actorId,
            CancellationToken cancellationToken = default);
    }
}