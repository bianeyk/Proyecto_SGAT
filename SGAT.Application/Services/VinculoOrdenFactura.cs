using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Constants;

namespace SGAT.Application.Services;

public sealed class VinculoOrdenFactura(
    IVinculoOrdenFacturaRepository ordenes, ITransactionManager transacciones,
    IAppLockManager bloqueos, IFechaServidorService fechaServidor, ICoberturasOrden coberturas) : IVinculoOrdenFactura
{
    public Task<IReadOnlyList<OrdenFacturableDto>> FacturablesAsync(CancellationToken cancellationToken) =>
        ordenes.ConsultarFacturablesAsync(cancellationToken);

    public async Task ComprobarAsync(int idOrden, FacturaLeidaDto leida, CancellationToken cancellationToken)
    {
        var orden = await ObtenerAsync(idOrden, cancellationToken);
        if ((Impedimento(orden, leida.IdCliente, leida.IdFactura) ?? Diferencia(orden, leida)) is { } impedimento)
            throw new InvalidOperationException(impedimento);
    }

    public async Task<DateTime?> VencimientoAsync(int idOrden, CancellationToken cancellationToken) =>
        (await ObtenerAsync(idOrden, cancellationToken)).VenceCredito;

    public async Task ExigirAbiertaAsync(int idOrden, CancellationToken cancellationToken)
    {
        // Con crédito, al anular la factura la deuda vuelve a la orden, aunque esté cerrada.
        if (await ObtenerAsync(idOrden, cancellationToken) is { Cerrada: true, VenceCredito: null })
            throw new InvalidOperationException(
                "La orden de esta factura ya tiene su cierre administrativo. La factura no se puede cambiar.");
    }

    public Task TomarNumeracionAsync() => bloqueos.TomarAsync(BloqueoOrden.NumeracionFacturas);

    public async Task TomarGarantiasAsync(IEnumerable<int> garantias)
    {
        foreach (var id in garantias.Order()) await bloqueos.TomarAsync($"garantias:cliente:{id}");
    }

    public Task GuardarAsync(int idOrden, FacturaLeidaDto leida, Func<string> nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken) =>
        EnTransaccionAsync(idOrden, nota, usuario, async () =>
        {
            await guardar();
            // Si el equipo ya se entregó, sus garantías existen: solo se enlazan con la factura.
            await coberturas.VincularFacturaAsync(idOrden, cancellationToken);
        }, async () =>
        {
            await ComprobarAsync(idOrden, leida, cancellationToken);
            await ComprobarFacturaAsync(leida, idOrden, cancellationToken);
        }, cancellationToken);

    public async Task GuardarSinOrdenAsync(
        FacturaLeidaDto leida, Func<Task> guardar, CancellationToken cancellationToken)
    {
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await ComprobarFacturaAsync(leida, null, cancellationToken);
        await guardar();
        await transaccion.CommitAsync();
    }

    public Task RetirarAsync(int idOrden, FacturaLeidaDto leida, string nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken) =>
        EnTransaccionAsync(idOrden, () => nota, usuario, guardar, async () =>
        {
            await ExigirAbiertaAsync(idOrden, cancellationToken);
            await ComprobarFacturaAsync(leida, idOrden, cancellationToken);
        }, cancellationToken);

    private async Task EnTransaccionAsync(int idOrden, Func<string> nota, string usuario,
        Func<Task> guardar, Func<Task> comprobar, CancellationToken cancellationToken)
    {
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await bloqueos.TomarAsync(RegistroTaller.Bloqueo(idOrden));
        await comprobar();
        await guardar();
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        await ordenes.AnotarAsync(idOrden, nota(), usuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    // La factura se leyó antes del bloqueo: otra persona pudo anularla, pagarla o vincularla a otra orden.
    private async Task ComprobarFacturaAsync(FacturaLeidaDto leida, int? idOrden, CancellationToken cancellationToken)
    {
        if (leida.IdFactura == 0) return;
        await bloqueos.TomarAsync(BloqueoOrden.Factura(leida.IdFactura));
        var guardada = await ordenes.ConsultarFacturaAsync(leida.IdFactura, cancellationToken);
        if (guardada is null || guardada.Anulada || guardada.Pagos != leida.Pagos || guardada.Garantias != leida.Garantias
            || (guardada.IdOrdenServicio ?? idOrden) != idOrden)
            throw new InvalidOperationException("La factura cambió. Recarga la página antes de continuar.");
    }

    private async Task<SituacionOrdenFacturaDto> ObtenerAsync(int idOrden, CancellationToken cancellationToken) =>
        await ordenes.ConsultarSituacionAsync(idOrden, cancellationToken)
            ?? throw new ArgumentException("Selecciona una orden de servicio válida.");

    // El valor de la orden ya incluye impuestos. Si no coincide, se detiene: no se ajusta la orden ni se crea otra deuda.
    private static string? Diferencia(SituacionOrdenFacturaDto orden, FacturaLeidaDto leida)
    {
        if (orden.Cerrada && leida.ConProductos)
            return $"La orden {orden.Codigo} ya está cerrada. Lo que se instaló va como servicio; otro producto se vende en una factura aparte.";
        if (leida.Total == orden.Valor) return null;
        var diferencia = Math.Abs(leida.Total - orden.Valor).Pesos();
        return $"La factura suma {leida.Total.Pesos()} y el valor final de la orden {orden.Codigo} es {orden.Valor.Pesos()}, con impuestos incluidos. "
            + $"La factura tiene {diferencia} {(leida.Total > orden.Valor ? "de más" : "de menos")}. Corrige los precios antes de guardar.";
    }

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
        if (orden.CubiertaPorGarantia)
            return $"La orden {orden.Codigo} está cubierta por una garantía aprobada.";
        return orden.IdFacturaVigente is int vigente && vigente != idFactura
            ? $"La orden {orden.Codigo} ya tiene la factura {orden.NumeroFacturaVigente}."
            : null;
    }
}
