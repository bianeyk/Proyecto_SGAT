using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Cartera;
using SGAT.Application.Services.Cartera;
using SGAT.Domain.Constants;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed partial class CarteraRepository
{
    public async Task<IReadOnlyList<OperacionCarteraDto>> AbiertasAsync(CancellationToken cancellationToken) =>
        [.. await DeFacturas().Where(o => o.Saldo > 0).ToListAsync(cancellationToken),
         .. await DeOrdenes().Where(o => o.Saldo > 0).ToListAsync(cancellationToken)];

    // Entregadas con un valor y sin factura: lo que falta por facturar, deban o no.
    public async Task<IReadOnlyList<OperacionCarteraDto>> SinFacturaAsync(int maximo, CancellationToken cancellationToken) =>
        await DeOrdenes(soloEntregadas: true).OrderBy(o => o.Fecha).Take(maximo).ToListAsync(cancellationToken);

    public async Task<CarteraClienteDto?> ClienteAsync(int idCliente, CancellationToken cancellationToken)
    {
        if (await context.Clientes.AsNoTracking().Where(c => c.IdCliente == idCliente).Select(c => c.Nombre)
                .SingleOrDefaultAsync(cancellationToken) is not { } nombre) return null;
        var pagos = await context.PagosCartera.AsNoTracking().Where(p => p.IdCliente == idCliente)
            .OrderByDescending(p => p.FechaPago).ThenByDescending(p => p.IdPagoCartera)
            .Select(p => new PagoClienteDto(p.FechaPago, p.Abono, p.MetodoPago.ToString(), p.Referencia, p.Observacion, p.CreatedAt,
                p.Usuario != null ? (p.Usuario.NombreCompleto == "" ? p.Usuario.UserName : p.Usuario.NombreCompleto)
                    : context.Auditorias.Where(a => a.Tabla == ReglasPago.Tabla && a.RegistroId == p.IdPagoCartera).OrderBy(a => a.IdAuditoria)
                        .Select(a => a.Usuario.NombreCompleto == "" ? a.Usuario.UserName : a.Usuario.NombreCompleto).FirstOrDefault(),
                p.IdFactura, p.Factura == null ? null : p.Factura.NumeroFactura,
                p.IdOrdenServicio, p.OrdenServicio == null ? null : p.OrdenServicio.Codigo))
            .ToListAsync(cancellationToken);
        return new(idCliente, nombre,
            [.. await DeFacturas().Where(o => o.IdCliente == idCliente).ToListAsync(cancellationToken),
             .. await DeOrdenes().Where(o => o.IdCliente == idCliente).ToListAsync(cancellationToken)], pagos);
    }

    private IQueryable<OperacionCarteraDto> DeFacturas() =>
        context.Facturas.AsNoTracking().Vigentes().Select(f => new OperacionCarteraDto
        {
            IdCliente = f.IdCliente, Cliente = f.Cliente.Nombre, IdFactura = f.IdFactura, NumeroFactura = f.NumeroFactura,
            // Las facturas anteriores apuntan a la orden desde su línea.
            IdOrdenServicio = f.IdOrdenServicio ?? f.Detalles.Where(d => d.OrdenServicioDetalle != null)
                .Select(d => (int?)d.OrdenServicioDetalle!.IdOrdenServicio).FirstOrDefault(),
            CodigoOrden = f.OrdenServicio == null ? null : f.OrdenServicio.Codigo,
            Fecha = f.FechaFactura, Total = f.Total, Saldo = f.SaldoPendiente, Exigible = true,
            PagosRegistrados = f.PagosCartera.Sum(p => (decimal?)p.Abono) ?? 0,
            UltimoPago = f.PagosCartera.Max(p => (DateTime?)p.FechaPago),
            // El acuerdo de una orden está en su crédito. La fecha de la factura es la del documento.
            Vencimiento = f.OrdenServicio!.FechaVencimientoCredito ?? f.FechaVencimiento
        });

    private IQueryable<OperacionCarteraDto> DeOrdenes(bool soloEntregadas = false) =>
        context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdGarantiaCliente == null && o.Equipo != null && o.CostoTotal > 0
                && o.IdEstadoServicio != EstadosServicioSistema.Cancelado
                && (o.EstadoOrden == EstadoOrden.Finalizado || o.EstadoOrden == EstadoOrden.NoReparable)
                && (!soloEntregadas || o.FechaEntrega != null)
                && !context.Facturas.Any(f => f.Estado != EstadoFacturaEnum.ANULADA && (f.IdOrdenServicio == o.IdOrdenServicio
                    || f.Detalles.Any(d => d.OrdenServicioDetalle != null && d.OrdenServicioDetalle.IdOrdenServicio == o.IdOrdenServicio)))
                && !context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == o.IdOrdenServicio
                    && s.Decision == CoberturaGarantiaEnum.APROBADA))
            .Select(o => new OperacionCarteraDto
            {
                IdCliente = o.Equipo!.IdCliente, Cliente = o.Equipo.Cliente.Nombre, IdOrdenServicio = o.IdOrdenServicio, CodigoOrden = o.Codigo,
                Fecha = o.FechaEntrega ?? o.FechaCierre ?? o.FechaIngreso, Total = o.CostoTotal,
                Saldo = o.CostoTotal - (o.PagosCartera.Where(p => p.IdFactura == null).Sum(p => (decimal?)p.Abono) ?? 0),
                PagosRegistrados = o.PagosCartera.Where(p => p.IdFactura == null).Sum(p => (decimal?)p.Abono) ?? 0,
                UltimoPago = o.PagosCartera.Where(p => p.IdFactura == null).Max(p => (DateTime?)p.FechaPago),
                Vencimiento = o.FechaVencimientoCredito, Exigible = o.FechaEntrega != null || o.ValorCredito != null
            });
}
