using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Constants;

namespace SGAT.Application.Services;

public sealed class VinculoOrdenFactura(
    IVinculoOrdenFacturaRepository ordenes, ITransactionManager transacciones,
    IAppLockManager bloqueos, IFechaServidorService fechaServidor) : IVinculoOrdenFactura
{
    public Task<IReadOnlyList<OrdenFacturableDto>> FacturablesAsync(CancellationToken cancellationToken) =>
        ordenes.ConsultarFacturablesAsync(cancellationToken);

    public async Task ComprobarAsync(int idOrden, int idCliente, int idFactura, CancellationToken cancellationToken)
    {
        var orden = await ObtenerAsync(idOrden, cancellationToken);
        if (Impedimento(orden, idCliente, idFactura) is { } impedimento)
            throw new InvalidOperationException(impedimento);
    }

    public async Task ExigirAbiertaAsync(int idOrden, CancellationToken cancellationToken)
    {
        if ((await ObtenerAsync(idOrden, cancellationToken)).Cerrada)
            throw new InvalidOperationException(
                "La orden de esta factura ya tiene su cierre administrativo. La factura no se puede cambiar.");
    }

    public Task GuardarAsync(int idOrden, int idCliente, int idFactura, string nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken) =>
        EnTransaccionAsync(idOrden, nota, usuario, guardar, async () =>
        {
            await ComprobarAsync(idOrden, idCliente, idFactura, cancellationToken);
            await ComprobarFacturaAsync(idFactura, idOrden, cancellationToken);
        }, cancellationToken);

    public Task RetirarAsync(int idOrden, string nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken) =>
        EnTransaccionAsync(idOrden, nota, usuario, guardar,
            () => ExigirAbiertaAsync(idOrden, cancellationToken), cancellationToken);

    private async Task EnTransaccionAsync(int idOrden, string nota, string usuario,
        Func<Task> guardar, Func<Task> comprobar, CancellationToken cancellationToken)
    {
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await bloqueos.TomarAsync(RegistroTaller.Bloqueo(idOrden));
        await comprobar();
        await guardar();
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        await ordenes.AnotarAsync(idOrden, nota, usuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    // La factura se leyó antes del bloqueo: otra persona pudo anularla o vincularla a otra orden.
    private async Task ComprobarFacturaAsync(int idFactura, int idOrden, CancellationToken cancellationToken)
    {
        if (idFactura == 0) return;
        await bloqueos.TomarAsync($"factura:{idFactura}");
        var guardada = await ordenes.ConsultarFacturaAsync(idFactura, cancellationToken);
        if (guardada is null || guardada.Anulada || (guardada.IdOrdenServicio ?? idOrden) != idOrden)
            throw new InvalidOperationException("La factura cambió. Recarga la página antes de continuar.");
    }

    private async Task<SituacionOrdenFacturaDto> ObtenerAsync(int idOrden, CancellationToken cancellationToken) =>
        await ordenes.ConsultarSituacionAsync(idOrden, cancellationToken)
            ?? throw new ArgumentException("Selecciona una orden de servicio válida.");

    private static string? Impedimento(SituacionOrdenFacturaDto orden, int idCliente, int idFactura)
    {
        if (orden.EsGarantia || orden.IdCliente is null)
            return "Las órdenes de garantía no se facturan desde aquí.";
        if (orden.IdCliente != idCliente)
            return $"La orden {orden.Codigo} es de otro cliente.";
        if (orden.IdEstadoServicio == EstadosServicioSistema.Cancelado)
            return $"La orden {orden.Codigo} está cancelada. Su cobro todavía no está definido.";
        if (!EstadoAtencion.TieneResultado(orden.Progreso))
            return $"La orden {orden.Codigo} no tiene resultado técnico. Se factura cuando el técnico lo registre.";
        if (orden.Cerrada)
            return $"La orden {orden.Codigo} ya tiene su cierre administrativo.";
        if (orden.CubiertaPorGarantia)
            return $"La orden {orden.Codigo} está cubierta por una garantía aprobada.";
        return orden.IdFacturaVigente is int vigente && vigente != idFactura
            ? $"La orden {orden.Codigo} ya tiene la factura {orden.NumeroFacturaVigente}."
            : null;
    }
}
