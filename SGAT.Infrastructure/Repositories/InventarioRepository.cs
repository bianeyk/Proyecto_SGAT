using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class InventarioRepository(ApplicationDbContext context) : IInventarioRepository
{
    public async Task<IReadOnlyList<int>> ProductosDeAsync(
        IReadOnlyCollection<int> unidades, CancellationToken cancellationToken) =>
        await context.LotesProducto.AsNoTracking().Where(l => unidades.Contains(l.IdLoteProducto))
            .Select(l => l.IdProducto).Distinct().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Producto>> CargarProductosAsync(
        IReadOnlyCollection<int> productos, CancellationToken cancellationToken)
    {
        await RefrescarAsync<Producto>(p => productos.Contains(p.IdProducto), cancellationToken);
        return await context.Productos.Where(p => productos.Contains(p.IdProducto)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LoteProducto>> CargarUnidadesAsync(
        IReadOnlyCollection<int> unidades, CancellationToken cancellationToken)
    {
        await RefrescarAsync<LoteProducto>(l => unidades.Contains(l.IdLoteProducto), cancellationToken);
        return await context.LotesProducto.Where(l => unidades.Contains(l.IdLoteProducto)).ToListAsync(cancellationToken);
    }

    // Quien llama pudo leerlos antes del bloqueo, y EF devolvería esa copia vieja.
    private async Task RefrescarAsync<T>(Func<T, bool> incluido, CancellationToken cancellationToken) where T : class
    {
        foreach (var entrada in context.ChangeTracker.Entries<T>().Where(e => incluido(e.Entity)).ToList())
        {
            if (entrada.State != EntityState.Unchanged)
                throw new InvalidOperationException("Hay cambios de inventario sin guardar. Guárdalos antes de mover unidades.");
            await entrada.ReloadAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<UnidadDisponibleDto>> DisponiblesAsync(int idProducto, CancellationToken cancellationToken) =>
        await context.LotesProducto.AsNoTracking()
            .Where(l => l.IdProducto == idProducto && l.Producto.Activo && l.EsIndividualizado && l.Estado == EstadoLoteProductoEnum.DISPONIBLE
                && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && l.Custodia == CustodiaLoteProductoEnum.LOCAL)
            .OrderBy(l => l.FechaIngreso).ThenBy(l => l.IdLoteProducto)
            .Select(l => new UnidadDisponibleDto(l.IdLoteProducto, l.Serial!, l.SerialFabricante)).ToListAsync(cancellationToken);

    public Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken) =>
        context.MovimientosInventario.AsNoTracking().Where(m => m.IdOperacion == operacion && m.FacturaDetalle != null)
            .Select(m => (int?)m.FacturaDetalle!.IdFactura).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DetalleCompraDto>> DetallesCompraAsync(
        IReadOnlyCollection<int> detalles, CancellationToken cancellationToken) =>
        await context.CompraDetalles.AsNoTracking().Where(d => detalles.Contains(d.IdCompraDetalle))
            .Select(d => new DetalleCompraDto(d.IdCompraDetalle, d.IdProducto, d.Compra.IdProveedor,
                d.Cantidad, d.CostoUnitario, d.Lotes.Any())).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReservaUnidadDto>> ReservasDeAsync(
        IReadOnlyCollection<int> unidades, CancellationToken cancellationToken)
    {
        var reservas = await context.MovimientosInventario.AsNoTracking()
            .Where(m => m.IdLoteProducto != null && unidades.Contains(m.IdLoteProducto.Value) && m.Tipo == TipoMovimientoEnum.RESERVA)
            .Select(m => new { m.IdMovimientoInventario, Lote = m.IdLoteProducto!.Value, m.IdOrdenServicio, m.IdFacturaDetalle })
            .ToListAsync(cancellationToken);
        return reservas.GroupBy(r => r.Lote).Select(g => g.MaxBy(r => r.IdMovimientoInventario)!)
            .Select(r => new ReservaUnidadDto(r.Lote, r.IdOrdenServicio, r.IdFacturaDetalle)).ToList();
    }

    public async Task<SaldoUnidadesDto> ContarUnidadesAsync(int idProducto, CancellationToken cancellationToken)
    {
        var propias = context.LotesProducto.AsNoTracking().Where(l => l.IdProducto == idProducto && l.EsIndividualizado
            && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && l.Custodia == CustodiaLoteProductoEnum.LOCAL);
        var reservadas = await propias.CountAsync(l => l.Estado == EstadoLoteProductoEnum.RESERVADO, cancellationToken);
        var disponibles = await propias.CountAsync(l => l.Estado == EstadoLoteProductoEnum.DISPONIBLE, cancellationToken);
        return new(disponibles + reservadas, reservadas);
    }

    public async Task<IReadOnlyList<MovimientoInventario>> MovimientosDeAsync(Guid operacion, CancellationToken cancellationToken) =>
        await context.MovimientosInventario.AsNoTracking().Include(m => m.LoteProducto)
            .Where(m => m.IdOperacion == operacion).OrderBy(m => m.NumeroLinea).ToListAsync(cancellationToken);

    public Task<string?> SerialPropioAsync(
        int idProducto, IReadOnlyCollection<string> seriales, CancellationToken cancellationToken) =>
        context.LotesProducto.AsNoTracking()
            .Where(l => l.IdProducto == idProducto && l.SerialFabricante != null && seriales.Contains(l.SerialFabricante)
                && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && l.Estado != EstadoLoteProductoEnum.BAJA)
            .Select(l => l.SerialFabricante).FirstOrDefaultAsync(cancellationToken);

    public void Agregar(MovimientoInventario movimiento) => context.MovimientosInventario.Add(movimiento);

    public void Agregar(Auditoria registro) => context.Auditorias.Add(registro);

    public Task GuardarAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
