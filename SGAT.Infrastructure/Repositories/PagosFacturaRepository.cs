using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class PagosFacturaRepository(ApplicationDbContext context) : IPagosFacturaRepository
{
    // El responsable de un pago anterior solo está en su registro de Auditorias.
    internal static Expression<Func<PagoCartera, PagoFacturaDto>> ADto(ApplicationDbContext context) => p => new PagoFacturaDto(
        p.IdPagoCartera, p.FechaPago, p.Abono, p.MetodoPago.ToString(), p.Referencia, p.Observacion, p.CreatedAt,
        p.Usuario != null ? (p.Usuario.NombreCompleto == "" ? p.Usuario.UserName : p.Usuario.NombreCompleto)
            : context.Auditorias.Where(a => a.Tabla == "PagosCartera" && a.RegistroId == p.IdPagoCartera).OrderBy(a => a.IdAuditoria)
                .Select(a => a.Usuario.NombreCompleto == "" ? a.Usuario.UserName : a.Usuario.NombreCompleto).FirstOrDefault());

    public async Task<PagosFacturaDto?> ConsultarAsync(int idFactura, CancellationToken cancellationToken)
    {
        var factura = await context.Facturas.AsNoTracking().Where(f => f.IdFactura == idFactura)
            .Select(f => new PagosFacturaDto
            {
                IdFactura = f.IdFactura, Numero = f.NumeroFactura, Cliente = f.Cliente.Nombre, Estado = f.Estado,
                FechaFactura = f.FechaFactura, IdOrdenServicio = f.IdOrdenServicio,
                CodigoOrden = f.OrdenServicio == null ? null : f.OrdenServicio.Codigo,
                FechaIngresoOrden = f.OrdenServicio == null ? null : f.OrdenServicio.FechaIngreso,
                FechaVencimiento = f.OrdenServicio!.FechaVencimientoCredito ?? f.FechaVencimiento,
                Total = f.Total, Saldo = f.SaldoPendiente, EstadoFactus = f.EstadoFacturaFactus
            }).SingleOrDefaultAsync(cancellationToken);
        return factura is null ? null : factura with
        {
            Pagos = await context.PagosCartera.AsNoTracking().Where(p => p.IdFactura == idFactura)
                .OrderByDescending(p => p.IdPagoCartera).Select(ADto(context)).ToListAsync(cancellationToken)
        };
    }

    public Task<Factura?> CargarAsync(int idFactura, CancellationToken cancellationToken) =>
        context.Facturas.SingleOrDefaultAsync(f => f.IdFactura == idFactura, cancellationToken);

    public void Agregar(Auditoria registro) => context.Auditorias.Add(registro);

    public Task GuardarAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
