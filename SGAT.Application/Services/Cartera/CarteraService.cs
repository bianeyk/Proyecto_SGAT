using SGAT.Application.DTOs.Cartera;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;

namespace SGAT.Application.Services.Cartera;

// Cada saldo tiene una sola fuente: la factura, o el valor de la orden menos sus pagos mientras no tenga factura.
public sealed partial class CarteraService(
    ICarteraRepository cartera, IOrdenServicioRepository ordenes, IPagosFacturaRepository facturas,
    IVinculoOrdenFacturaRepository historial, ITransactionManager transacciones, IAppLockManager bloqueos,
    IFechaServidorService fechaServidor) : ICarteraService
{
    public const int PorPagina = 25;
    public const int MaximoSinFactura = 100;

    public async Task<CarteraDto> ConsultarAsync(string? cliente, int pagina, CancellationToken cancellationToken = default)
    {
        var hoy = (await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken)).Date;
        var deudas = (await cartera.AbiertasAsync(cancellationToken)).Where(o => o.Exigible).Select(o => ConMora(o, hoy))
            .GroupBy(o => o.IdCliente).Select(DeCliente).OrderByDescending(d => d.Total).ThenBy(d => d.Cliente).ToList();
        var texto = ReglasPago.Opcional(cliente);
        var visibles = texto is null ? deudas
            : deudas.Where(d => d.Cliente.Contains(texto, StringComparison.CurrentCultureIgnoreCase)).ToList();
        return new(visibles.Skip((Math.Clamp(pagina, 1, 1000) - 1) * PorPagina).Take(PorPagina).ToList(), visibles.Count,
            visibles.Sum(d => d.PorOrdenes), visibles.Sum(d => d.PorVentas), visibles.Sum(d => d.EnMora),
            await cartera.SinFacturaAsync(MaximoSinFactura, cancellationToken));
    }

    public async Task<CarteraClienteDto?> ClienteAsync(int idCliente, CancellationToken cancellationToken = default)
    {
        var hoy = (await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken)).Date;
        return await cartera.ClienteAsync(idCliente, cancellationToken) is { } cuenta
            ? cuenta with { Operaciones = cuenta.Operaciones.Select(o => ConMora(o, hoy)).OrderByDescending(o => o.Fecha).ToList() }
            : null;
    }

    public async Task<CuentaOrdenDto?> OrdenAsync(int idOrden, CancellationToken cancellationToken = default)
    {
        if (await cartera.CuentaOrdenAsync(idOrden, cancellationToken) is not { } cuenta) return null;
        var hoy = (await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken)).Date;
        return cuenta with { DiasMora = Mora(cuenta.Saldo, cuenta.Credito?.Vencimiento, hoy) };
    }

    // Vence al terminar el día acordado: ese día todavía no hay mora.
    internal static int Mora(decimal saldo, DateTime? vencimiento, DateTime hoy) =>
        saldo > 0 && vencimiento is DateTime vence ? Math.Max(0, (hoy.Date - vence.Date).Days) : 0;

    private static OperacionCarteraDto ConMora(OperacionCarteraDto operacion, DateTime hoy) =>
        operacion with { DiasMora = operacion.Exigible ? Mora(operacion.Saldo, operacion.Vencimiento, hoy) : 0 };

    private static DeudaClienteDto DeCliente(IGrouping<int, OperacionCarteraDto> operaciones) => new(
        operaciones.Key, operaciones.First().Cliente,
        operaciones.Where(o => o.EsOrden).Sum(o => o.Saldo), operaciones.Where(o => !o.EsOrden).Sum(o => o.Saldo),
        operaciones.Where(o => o.DiasMora > 0).Sum(o => o.Saldo), operaciones.Max(o => o.DiasMora),
        operaciones.Where(o => o.DiasMora == 0 && o.Vencimiento.HasValue).Min(o => o.Vencimiento));
}
