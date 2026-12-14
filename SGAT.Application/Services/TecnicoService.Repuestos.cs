using System.Data;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public partial class TecnicoService
{
    public Task<IReadOnlyList<RepuestoDisponibleDto>> BuscarRepuestosAsync(
        string? termino, CancellationToken cancellationToken = default) => _repuestos.BuscarAsync(termino, cancellationToken);

    public Task<IReadOnlyList<UnidadDisponibleDto>> UnidadesDeRepuestoAsync(
        int idProducto, CancellationToken cancellationToken = default) => _repuestos.UnidadesAsync(idProducto, cancellationToken);

    public Task ReservarRepuestoAsync(
        ReservarRepuestoDto dto, string actorId, CancellationToken cancellationToken = default) =>
        EnTransaccionAsync(dto.OrdenId, async () =>
        {
            if (dto.Operacion == Guid.Empty || dto.IdProducto <= 0)
                throw new ArgumentException("Selecciona el repuesto.");
            var orden = await ObtenerResponsableAsync(dto.OrdenId, actorId, cancellationToken);
            if (await _repuestos.YaReservadoAsync(dto, cancellationToken)) return;
            ExigirRepuestosEditables(orden, dto.Version);
            var detalle = await _repuestos.ReservarAsync(dto, orden, actorId, cancellationToken);
            await RegistrarRepuestoAsync(orden, detalle, actorId, cancellationToken);
        }, IsolationLevel.ReadCommitted);

    public Task CambiarRepuestoAsync(
        CambiarRepuestoDto dto, string actorId, CancellationToken cancellationToken = default) =>
        EnTransaccionAsync(dto.OrdenId, async () =>
        {
            var orden = await ObtenerResponsableAsync(dto.OrdenId, actorId, cancellationToken);
            ExigirRepuestosEditables(orden, dto.Version);
            if (dto.Accion == AccionRepuesto.Instalar && orden.EstadoOrden != EstadoOrden.EnReparacion)
                throw new InvalidOperationException($"Pasa la orden a \"{EstadoOrden.EnReparacion.Texto()}\" antes de instalar un repuesto.");
            var detalle = await _repuestos.CambiarAsync(dto, orden, actorId, cancellationToken);
            await RegistrarRepuestoAsync(orden, detalle, actorId, cancellationToken);
        }, IsolationLevel.ReadCommitted);

    // Sirve también para los servicios.
    private static void ExigirRepuestosEditables(OrdenServicio orden, string version)
    {
        ExigirVersion(orden, version);
        if (EsGarantia(orden) || !EsOrdenEditable(orden))
            throw new InvalidOperationException("La orden ya no admite cambios en sus repuestos ni en sus servicios.");
    }

    private async Task RegistrarRepuestoAsync(
        OrdenServicio orden, string detalle, string actorId, CancellationToken cancellationToken, string evento = "Repuestos")
    {
        var ahora = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        await GuardarCambioAsync(orden, RegistroTaller.Crear(orden, evento, detalle, actorId, ahora), detalle, cancellationToken);
    }
}
