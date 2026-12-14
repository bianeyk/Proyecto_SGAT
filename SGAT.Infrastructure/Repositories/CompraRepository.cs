using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Compras;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class CompraRepository(ApplicationDbContext context) : ICompraRepository
{
    // No hay columna de estado: la compra está anulada si sus unidades salieron con un ajuste que lleva proveedor.
    private IQueryable<MovimientoInventario> Anulaciones => context.MovimientosInventario.AsNoTracking()
        .Where(m => m.Tipo == TipoMovimientoEnum.AJUSTE_SALIDA && m.IdProveedor != null && m.LoteProducto!.CompraDetalle != null);

    public async Task<PagedResult<CompraResumenDto>> ConsultarAsync(FiltroComprasDto filtro, CancellationToken cancellationToken)
    {
        var consulta = Filtrar(filtro);
        return new PagedResult<CompraResumenDto>
        {
            TotalCount = await consulta.CountAsync(cancellationToken),
            Items = await consulta.OrderByDescending(c => c.FechaCompra).ThenByDescending(c => c.IdCompra)
                .Skip((filtro.Pagina - 1) * PaginacionHelper.TamanoPredeterminado).Take(PaginacionHelper.TamanoPredeterminado)
                .Select(c => new CompraResumenDto(c.IdCompra, c.FechaCompra, c.Proveedor.Nombre, c.NumFactura,
                    c.Detalles.Sum(d => d.Cantidad), c.Total,
                    Anulaciones.Any(m => m.LoteProducto!.CompraDetalle!.IdCompra == c.IdCompra))).ToListAsync(cancellationToken)
        };
    }

    private IQueryable<Compra> Filtrar(FiltroComprasDto filtro)
    {
        var consulta = context.Compras.AsNoTracking();
        if (filtro.IdProveedor is int proveedor) consulta = consulta.Where(c => c.IdProveedor == proveedor);
        if (!string.IsNullOrWhiteSpace(filtro.Documento))
            consulta = consulta.Where(c => c.NumFactura != null && c.NumFactura.Contains(filtro.Documento.Trim()));
        if (filtro.Desde is DateTime desde) consulta = consulta.Where(c => c.FechaCompra >= desde.Date);
        if (filtro.Hasta is DateTime hasta && hasta.Date < DateTime.MaxValue.Date)
            consulta = consulta.Where(c => c.FechaCompra < hasta.Date.AddDays(1));
        return consulta;
    }

    public async Task<CompraDetalleDto?> DetalleAsync(int id, CancellationToken cancellationToken)
    {
        var compra = await ConLineasAsync(id, cancellationToken);
        return compra is null ? null : compra with
        {
            Anulacion = await Anulaciones.Where(m => m.LoteProducto!.CompraDetalle!.IdCompra == id)
                .OrderBy(m => m.IdMovimientoInventario)
                .Select(m => new AnulacionCompraDto(m.CreatedAt,
                    m.Usuario!.NombreCompleto == "" ? m.Usuario.UserName! : m.Usuario.NombreCompleto, m.Observacion, m.IdOperacion))
                .FirstOrDefaultAsync(cancellationToken)
        };
    }

    private Task<CompraDetalleDto?> ConLineasAsync(int id, CancellationToken cancellationToken) =>
        context.Compras.AsNoTracking().AsSplitQuery().Where(c => c.IdCompra == id)
            .Select(c => new CompraDetalleDto
            {
                IdCompra = c.IdCompra, IdProveedor = c.IdProveedor, Proveedor = c.Proveedor.Nombre, Documento = c.NumFactura, Fecha = c.FechaCompra,
                Total = c.Total, Observaciones = c.Observaciones,
                FechaRegistro = context.MovimientosInventario.Where(m => m.LoteProducto!.CompraDetalle!.IdCompra == c.IdCompra)
                    .Min(m => (DateTime?)m.CreatedAt),
                RegistradaPor = c.Usuario.NombreCompleto == "" ? c.Usuario.UserName! : c.Usuario.NombreCompleto,
                ReclamoAbierto = context.GarantiasProveedor.Where(ReclamosProveedor.Abierto)
                    .Any(g => g.LoteProducto.CompraDetalle!.IdCompra == c.IdCompra),
                Lineas = c.Detalles.OrderBy(d => d.IdCompraDetalle).Select(d => new LineaCompraDetalleDto(
                    d.IdProducto, d.Producto.Nombre, d.Cantidad, d.CostoUnitario, d.Subtotal,
                    d.Lotes.OrderBy(l => l.IdLoteProducto).Select(l => new UnidadCompraDto(l.IdLoteProducto, l.Serial, l.SerialFabricante,
                        l.Estado, l.FechaIngreso, l.FechaFinGarantiaProveedor)).ToList())).ToList()
            }).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<OpcionCompraDto>> ProveedoresAsync(bool soloActivos, CancellationToken cancellationToken) =>
        await context.Proveedores.AsNoTracking().Where(p => p.Activo || !soloActivos).OrderBy(p => p.Nombre)
            .Select(p => new OpcionCompraDto(p.IdProveedor, p.Nombre)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OpcionCompraDto>> ProductosActivosAsync(CancellationToken cancellationToken) =>
        await context.Productos.AsNoTracking().Where(p => p.Activo).OrderBy(p => p.Nombre)
            .Select(p => new OpcionCompraDto(p.IdProducto, p.Codigo == null ? p.Nombre : p.Nombre + " · " + p.Codigo))
            .ToListAsync(cancellationToken);

    public Task<bool> ProveedorActivoAsync(int idProveedor, CancellationToken cancellationToken) =>
        context.Proveedores.AnyAsync(p => p.IdProveedor == idProveedor && p.Activo, cancellationToken);

    public Task<bool> DocumentoExisteAsync(int idProveedor, string documento, CancellationToken cancellationToken) =>
        context.Compras.AnyAsync(c => c.IdProveedor == idProveedor && c.NumFactura == documento
            && !Anulaciones.Any(m => m.LoteProducto!.CompraDetalle!.IdCompra == c.IdCompra), cancellationToken);

    public async Task<string?> SerialFabricanteExistenteAsync(
        IReadOnlyCollection<(int IdProducto, string Serial)> seriales, CancellationToken cancellationToken)
    {
        foreach (var grupo in seriales.GroupBy(s => s.IdProducto, s => s.Serial))
        {
            var buscados = grupo.ToList();
            var existente = await context.LotesProducto.AsNoTracking()
                .Where(l => l.IdProducto == grupo.Key && l.SerialFabricante != null && buscados.Contains(l.SerialFabricante)
                    && !Anulaciones.Any(m => m.IdLoteProducto == l.IdLoteProducto))
                .Select(l => l.SerialFabricante).FirstOrDefaultAsync(cancellationToken);
            if (existente is not null) return existente;
        }
        return null;
    }

    public Task<Compra?> DeOperacionAsync(Guid operacion, CancellationToken cancellationToken) =>
        context.Compras.AsNoTracking().Include(c => c.Detalles.OrderBy(d => d.IdCompraDetalle))
            .FirstOrDefaultAsync(c => context.MovimientosInventario.Any(m => m.IdOperacion == operacion
                && m.LoteProducto != null && m.LoteProducto.CompraDetalle != null
                && m.LoteProducto.CompraDetalle.IdCompra == c.IdCompra), cancellationToken);

    public async Task AgregarAsync(Compra compra, CancellationToken cancellationToken)
    {
        context.Compras.Add(compra);
        await context.SaveChangesAsync(cancellationToken);
    }
}
