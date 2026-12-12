using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class CambiosGarantiasRepository(ApplicationDbContext context) : ICambiosGarantiasRepository
{
    public Task<GarantiaProveedor?> CargarProveedorAsync(int id, CancellationToken cancellationToken = default)
        => context.GarantiasProveedor.FindAsync([id], cancellationToken).AsTask();

    public Task<GarantiaCliente?> CargarClienteAsync(int id, CancellationToken cancellationToken = default)
        => context.GarantiasCliente.FindAsync([id], cancellationToken).AsTask();

    public Task<OrdenServicio?> CargarOrdenAsync(int id, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.Include(o => o.Equipo)
            .SingleOrDefaultAsync(o => o.IdOrdenServicio == id, cancellationToken);

    public Task<Equipo?> CargarEquipoAsync(int id, CancellationToken cancellationToken = default)
        => context.Equipos.FindAsync([id], cancellationToken).AsTask();

    public Task<bool> EsAtencionVigenteAsync(OrdenServicio orden, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.EsVigenteAsync(orden, cancellationToken);

    public Task<LoteProducto?> CargarLoteAsync(int id, CancellationToken cancellationToken = default)
        => context.LotesProducto.FindAsync([id], cancellationToken).AsTask();

    public Task<OperacionGarantiaRegistrada?> BuscarOperacionAsync(string clave, CancellationToken cancellationToken = default)
        => context.Auditorias.AsNoTracking().Where(a => a.Modulo == "Garantias" && a.Observacion == clave)
            .Select(a => new OperacionGarantiaRegistrada(a.RegistroId, a.ValoresNuevos)).SingleOrDefaultAsync(cancellationToken);

    public Task<int> ObtenerEstadoRecibidoAsync(CancellationToken cancellationToken = default)
        => context.EstadosServicio.AsNoTracking().Where(e => e.Nombre == "RECIBIDO")
            .Select(e => e.IdEstadoServicio).SingleAsync(cancellationToken);

    public Task<int?> ObtenerEquipoOriginalAsync(int idOrden, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == idOrden)
            .Select(o => o.IdEquipo).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> EquipoCorrespondeAsync(int idEquipo, int idCliente, CancellationToken cancellationToken = default)
        => context.Equipos.AsNoTracking().AnyAsync(e => e.IdEquipo == idEquipo && e.IdCliente == idCliente, cancellationToken);

    public void Agregar(GarantiaProveedor garantia) => context.GarantiasProveedor.Add(garantia);
    public void Agregar(GarantiaCliente garantia) => context.GarantiasCliente.Add(garantia);
    public void Agregar(OrdenServicio orden) => context.OrdenesServicio.Add(orden);
    public void Agregar(MovimientoInventario movimiento) => context.MovimientosInventario.Add(movimiento);
    public void Agregar(Auditoria auditoria) => context.Auditorias.Add(auditoria);

    public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Los cambios de garantías requieren una transacción activa.");

        return context.SaveChangesAsync(cancellationToken);
    }
}
