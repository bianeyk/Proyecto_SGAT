using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Application.Services.Cartera;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public sealed class PagosFacturaService(
    IPagosFacturaRepository pagos, IVinculoOrdenFacturaRepository ordenes, ITransactionManager transacciones,
    IAppLockManager bloqueos, IFechaServidorService fechaServidor, ICarteraRepository cartera) : IPagosFacturaService
{
    private const string FacturaCambio = "El saldo de la factura cambió. Revisa los pagos registrados antes de continuar.";

    public async Task<PagosFacturaDto?> ConsultarAsync(int idFactura, CancellationToken cancellationToken = default)
    {
        if (await pagos.ConsultarAsync(idFactura, cancellationToken) is not { } factura) return null;
        var hoy = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        return factura with
        {
            Eventos = await cartera.EventosFacturaAsync(idFactura, cancellationToken),
            DiasMora = factura.Estado == EstadoFacturaEnum.PENDIENTE ? CarteraService.Mora(factura.Saldo, factura.FechaVencimiento, hoy) : 0
        };
    }

    public async Task RegistrarAsync(
        RegistrarPagoDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        var metodo = ReglasPago.Validar(dto, idUsuario);
        var vista = await pagos.ConsultarAsync(dto.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Factura no encontrada.");

        await using var transaccion = await transacciones.BeginTransactionAsync();
        if (vista.IdOrdenServicio is int orden) await bloqueos.TomarAsync(RegistroTaller.Bloqueo(orden));
        await bloqueos.TomarAsync(BloqueoOrden.Factura(dto.Id));
        var factura = await CargarVigenteAsync(dto, vista.IdOrdenServicio, cancellationToken);
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        ReglasPago.ValidarFecha(dto.Fecha, vista.PrimerDiaDePago, ahora);

        var pago = ReglasPago.Crear(dto, metodo, factura.IdCliente, idUsuario, ahora);
        pago.IdOrdenServicio = factura.IdOrdenServicio;
        ReglasPago.Aplicar(factura, pago);
        await pagos.GuardarAsync(cancellationToken);
        pagos.Agregar(ReglasPago.Registro(pago, $"factura {factura.NumeroFactura}", dto.SaldoVisto, ahora));
        await pagos.GuardarAsync(cancellationToken);
        if (factura.IdOrdenServicio is int idOrden)
            await ordenes.AnotarAsync(idOrden, Nota(factura), idUsuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    // Con los bloqueos tomados se vuelve a leer: un pago, una anulación o un vínculo pudo llegar antes.
    private async Task<Factura> CargarVigenteAsync(RegistrarPagoDto dto, int? idOrden, CancellationToken cancellationToken)
    {
        var factura = await pagos.CargarAsync(dto.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Factura no encontrada.");
        if (factura.Estado != EstadoFacturaEnum.PENDIENTE)
            throw new InvalidOperationException(factura.Estado == EstadoFacturaEnum.ANULADA
                ? "La factura está anulada y no admite pagos." : "La factura ya está pagada.");
        if (factura.SaldoPendiente != dto.SaldoVisto || factura.IdOrdenServicio != idOrden)
            throw new InvalidOperationException(FacturaCambio);
        return factura;
    }

    // El historial de la orden lo ven también técnicos ajenos: va sin importes.
    private static string Nota(Factura factura) => factura.Estado == EstadoFacturaEnum.PAGADA
        ? $"Factura {factura.NumeroFactura} pagada."
        : $"Abono registrado en la factura {factura.NumeroFactura}.";
}
