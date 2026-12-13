using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class PagosFacturaRepository(ApplicationDbContext context) : IPagosFacturaRepository
{
    public Task<PagosFacturaDto?> ConsultarAsync(int idFactura, CancellationToken cancellationToken) =>
        context.Facturas.AsNoTracking().Where(f => f.IdFactura == idFactura)
            .Select(f => new PagosFacturaDto
            {
                IdFactura = f.IdFactura, Numero = f.NumeroFactura, Cliente = f.Cliente.Nombre, Estado = f.Estado,
                FechaFactura = f.FechaFactura, IdOrdenServicio = f.IdOrdenServicio,
                CodigoOrden = f.OrdenServicio == null ? null : f.OrdenServicio.Codigo,
                Total = f.Total, Saldo = f.SaldoPendiente, EstadoFactus = f.EstadoFacturaFactus,
                Pagos = f.PagosCartera.OrderByDescending(p => p.IdPagoCartera).Select(p => new PagoFacturaDto(
                    p.IdPagoCartera, p.FechaPago, p.Abono, p.MetodoPago.ToString(), p.Referencia, p.Observacion, p.CreatedAt,
                    context.Auditorias.Where(a => a.Tabla == "PagosCartera" && a.RegistroId == p.IdPagoCartera)
                        .OrderBy(a => a.IdAuditoria)
                        .Select(a => a.Usuario.NombreCompleto == "" ? a.Usuario.UserName : a.Usuario.NombreCompleto)
                        .FirstOrDefault())).ToList()
            }).SingleOrDefaultAsync(cancellationToken);

    public Task<Factura?> CargarAsync(int idFactura, CancellationToken cancellationToken) =>
        context.Facturas.SingleOrDefaultAsync(f => f.IdFactura == idFactura, cancellationToken);

    public void Agregar(Auditoria registro) => context.Auditorias.Add(registro);

    public Task GuardarAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
