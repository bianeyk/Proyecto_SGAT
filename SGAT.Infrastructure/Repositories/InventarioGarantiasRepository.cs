using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class InventarioGarantiasRepository(ApplicationDbContext context) : IInventarioGarantiasRepository
{
    public Task<PagedResult<LoteGarantiasDto>> BuscarLotesAsync(
        FiltroLotesGarantiasDto filtro, CancellationToken cancellationToken = default)
    {
        var consulta = context.LotesProducto.AsNoTracking().AsQueryable();

        if (filtro.IdProducto is int producto)
            consulta = consulta.Where(l => l.IdProducto == producto);
        if (filtro.IdProveedor is int proveedor)
            consulta = consulta.Where(l => l.CompraDetalle != null && l.CompraDetalle.Compra.IdProveedor == proveedor);
        if (!string.IsNullOrWhiteSpace(filtro.Serial))
            consulta = consulta.Where(l => l.Serial == filtro.Serial);
        if (!string.IsNullOrWhiteSpace(filtro.SerialFabricante))
            consulta = consulta.Where(l => l.SerialFabricante == filtro.SerialFabricante);
        if (filtro.Estado is { } estado)
            consulta = consulta.Where(l => l.Estado == estado);
        if (filtro.SoloPropiasSinReclamo)
            consulta = consulta.Where(l => l.EsIndividualizado && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
                && !l.GarantiasProveedor.AsQueryable().Any(ReclamosProveedor.Abierto));

        return PaginacionGarantias.ObtenerAsync(ProyectarLotes(consulta.OrderBy(l => l.IdLoteProducto)),
            filtro.Pagina, cancellationToken);
    }

    public Task<LoteGarantiasDto?> ObtenerLoteAsync(int idLoteProducto, CancellationToken cancellationToken = default)
        => ProyectarLotes(context.LotesProducto.AsNoTracking().Where(l => l.IdLoteProducto == idLoteProducto))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<long> ConsultarDisponibilidadAsync(int idProducto, CancellationToken cancellationToken = default)
        => context.LotesProducto.AsNoTracking().Where(l => l.IdProducto == idProducto)
            .SumAsync(l => (long)l.CantidadDisponible, cancellationToken);

    public Task<PagedResult<MovimientoGarantiasDto>> BuscarMovimientosAsync(
        FiltroMovimientosGarantiasDto filtro, CancellationToken cancellationToken = default)
    {
        var consulta = FiltrarMovimientos(filtro)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.IdMovimientoInventario);
        return PaginacionGarantias.ObtenerAsync(ProyectarMovimientos(consulta), filtro.Pagina, cancellationToken);
    }

    public Task<MovimientoGarantiasDto?> ObtenerMovimientoDeOperacionAsync(
        Guid idOperacion, int numeroLinea, CancellationToken cancellationToken = default)
        => ProyectarMovimientos(context.MovimientosInventario.AsNoTracking()
                .Where(m => m.IdOperacion == idOperacion && m.NumeroLinea == numeroLinea))
            .SingleOrDefaultAsync(cancellationToken);

    private IQueryable<MovimientoInventario> FiltrarMovimientos(FiltroMovimientosGarantiasDto filtro)
    {
        var consulta = context.MovimientosInventario.AsNoTracking().AsQueryable();
        if (filtro.IdLoteProducto is int lote)
            consulta = consulta.Where(m => m.IdLoteProducto == lote);
        if (filtro.IdProducto is int producto)
            consulta = consulta.Where(m => m.IdProducto == producto);
        if (filtro.IdProveedor is int proveedor)
            consulta = consulta.Where(m => m.IdProveedor == proveedor);
        if (filtro.IdGarantiaProveedor is int reclamo)
            consulta = consulta.Where(m => m.IdGarantiaProveedor == reclamo);
        if (filtro.IdOrdenServicio is int orden)
            consulta = consulta.Where(m => m.IdOrdenServicio == orden);
        if (filtro.IdFacturaDetalle is int detalle)
            consulta = consulta.Where(m => m.IdFacturaDetalle == detalle);
        if (filtro.IdOperacion is Guid operacion)
            consulta = consulta.Where(m => m.IdOperacion == operacion);
        if (filtro.Tipo is { } tipo)
            consulta = consulta.Where(m => m.Tipo == tipo);
        if (filtro.Desde is DateTime desde)
            consulta = consulta.Where(m => m.CreatedAt >= desde);
        if (filtro.HastaExclusiva is DateTime hasta)
            consulta = consulta.Where(m => m.CreatedAt < hasta);
        return consulta;
    }

    private static IQueryable<LoteGarantiasDto> ProyectarLotes(IQueryable<LoteProducto> consulta)
        => consulta.Select(l => new LoteGarantiasDto(
            l.IdLoteProducto, l.IdProducto, l.Producto.Nombre, l.IdCompraDetalle,
            l.CompraDetalle != null ? l.CompraDetalle.Compra.IdProveedor : null,
            l.NumeroLote, l.Serial, l.SerialFabricante, l.EsIndividualizado, l.Estado, l.Propiedad, l.Custodia,
            l.CantidadInicial, l.CantidadDisponible, l.CostoUnitario, l.FechaIngreso,
            l.GarantiaProveedorDias, l.FechaFinGarantiaProveedor, l.Version));

    private static IQueryable<MovimientoGarantiasDto> ProyectarMovimientos(IQueryable<MovimientoInventario> consulta)
        => consulta.Select(m => new MovimientoGarantiasDto(
            m.IdMovimientoInventario, m.IdProducto, m.IdProveedor, m.IdLoteProducto,
            m.LoteProducto != null ? m.LoteProducto.Serial : null,
            m.IdGarantiaProveedor, m.IdOrdenServicio, m.IdFacturaDetalle, m.Tipo, m.Cantidad,
            m.StockAnterior, m.StockNuevo, m.CostoUnitarioAplicado, m.IdOperacion, m.NumeroLinea,
            m.IdUsuario, m.CreatedAt, m.Observacion));
}
