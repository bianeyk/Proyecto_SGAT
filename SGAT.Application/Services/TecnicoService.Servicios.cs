using System.Data;
using SGAT.Application.DTOs.Servicio;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// El técnico registra qué hizo. Los plazos de garantía los ajustan el Administrador y el Gerente desde la orden.
public partial class TecnicoService
{
    private const string EventoServicios = "Servicios";
    private const int MaximoServicios = 30;
    private const int MaximoObservacionServicio = 500;

    public Task AgregarServicioAsync(
        AgregarServicioOrdenDto dto, string actorId, CancellationToken cancellationToken = default) =>
        EnTransaccionAsync(dto.OrdenId, async () =>
        {
            var observacion = Opcional(dto.Observacion);
            if (observacion?.Length > MaximoObservacionServicio)
                throw new ArgumentException($"La observación no puede superar {MaximoObservacionServicio} caracteres.");
            var orden = await ObtenerResponsableAsync(dto.OrdenId, actorId, cancellationToken);
            ExigirRepuestosEditables(orden, dto.Version);
            if (await _servicios.ObtenerAsync(dto.IdServicio, cancellationToken) is not { Activo: true } servicio)
                throw new ArgumentException("Selecciona un servicio activo del catálogo.");
            var registrados = await _servicios.DeOrdenAsync(orden.IdOrdenServicio, cancellationToken);
            if (registrados.Any(s => s.IdServicio == servicio.IdServicio))
                throw new InvalidOperationException("Ese servicio ya está en la orden.");
            if (registrados.Count >= MaximoServicios)
                throw new InvalidOperationException($"Una orden admite máximo {MaximoServicios} servicios.");
            _servicios.Agregar(new OrdenServicioDetalle
            {
                IdOrdenServicio = orden.IdOrdenServicio, IdServicio = servicio.IdServicio, Descripcion = servicio.Nombre,
                Observacion = observacion, IdUsuarioCrea = actorId,
                CreatedAt = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken)
            });
            await RegistrarRepuestoAsync(orden, $"Servicio agregado: {servicio.Nombre}.", actorId, cancellationToken, EventoServicios);
        }, IsolationLevel.ReadCommitted);

    public Task QuitarServicioAsync(
        QuitarServicioOrdenDto dto, string actorId, CancellationToken cancellationToken = default) =>
        EnTransaccionAsync(dto.OrdenId, async () =>
        {
            var orden = await ObtenerResponsableAsync(dto.OrdenId, actorId, cancellationToken);
            ExigirRepuestosEditables(orden, dto.Version);
            var detalle = await _servicios.ObtenerDeOrdenAsync(orden.IdOrdenServicio, dto.IdDetalle, cancellationToken)
                ?? throw new InvalidOperationException("Ese servicio no es de esta orden.");
            _servicios.Quitar(detalle);
            await RegistrarRepuestoAsync(orden, $"Servicio retirado: {detalle.Descripcion}.", actorId, cancellationToken, EventoServicios);
        }, IsolationLevel.ReadCommitted);

    // Al terminar, la garantía general toma el mayor plazo de sus servicios. Si un gestor ya la definió, se respeta.
    private async Task FijarPlazoGarantiaAsync(OrdenServicio orden, EstadoOrden resultado, CancellationToken cancellationToken)
    {
        if (EsGarantia(orden)) return;
        if (resultado != EstadoOrden.Finalizado)
        {
            orden.GarantiaDias = null;
            return;
        }
        if (orden.GarantiaDias.HasValue && await _tecnicoRepo.TieneRegistroAsync(
                orden.IdOrdenServicio, RegistroTaller.PlazoGeneral, cancellationToken)) return;
        orden.GarantiaDias = (await _servicios.DeOrdenAsync(orden.IdOrdenServicio, cancellationToken))
            .Select(s => _politica.Predeterminado(null, s.GarantiaDias))
            .DefaultIfEmpty(_politica.Predeterminado(null, null)).Max();
    }
}
