using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class RepuestosOrdenRepository(ApplicationDbContext context) : IRepuestosOrdenRepository
{
    public async Task<IReadOnlyList<RepuestoOrdenDto>> ConsultarAsync(int idOrden, CancellationToken cancellationToken) =>
        await context.OrdenServicioDetalleProductos.AsNoTracking().Where(d => d.IdOrdenServicio == idOrden)
            .OrderBy(d => d.IdOrdenServicioDetalleProducto)
            .Select(d => new RepuestoOrdenDto(d.IdOrdenServicioDetalleProducto, d.Producto.Nombre,
                d.LoteProducto.Serial ?? d.LoteProducto.NumeroLote, d.LoteProducto.SerialFabricante, d.PrecioUnitario, d.Estado,
                d.Producto.Condicion, d.GarantiaDias))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RepuestoDisponibleDto>> BuscarAsync(
        string termino, int maximo, CancellationToken cancellationToken) =>
        await context.Productos.AsNoTracking()
            .Where(p => p.Activo && (p.Nombre.Contains(termino) || (p.Codigo != null && p.Codigo.Contains(termino))))
            .Select(p => new
            {
                p.IdProducto, p.Nombre, p.Codigo, Precio = p.PrecioDescuento ?? p.PrecioVenta,
                Disponibles = p.Lotes.Count(l => l.EsIndividualizado && l.Estado == EstadoLoteProductoEnum.DISPONIBLE
                    && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && l.Custodia == CustodiaLoteProductoEnum.LOCAL)
            })
            .Where(p => p.Disponibles > 0).OrderBy(p => p.Nombre).ThenBy(p => p.IdProducto).Take(maximo)
            .Select(p => new RepuestoDisponibleDto(p.IdProducto, p.Nombre, p.Codigo, p.Disponibles, p.Precio))
            .ToListAsync(cancellationToken);

    public Task<OrdenServicioDetalleProducto?> ObtenerAsync(int idOrden, int idRepuesto, CancellationToken cancellationToken) =>
        context.OrdenServicioDetalleProductos.Include(d => d.Producto).Include(d => d.LoteProducto)
            .SingleOrDefaultAsync(d => d.IdOrdenServicio == idOrden && d.IdOrdenServicioDetalleProducto == idRepuesto, cancellationToken);

    public async Task<IReadOnlyList<OrdenServicioDetalleProducto>> EnEstadoAsync(
        int idOrden, EstadoOrdenServicioProductoEnum estado, CancellationToken cancellationToken) =>
        await context.OrdenServicioDetalleProductos
            .Where(d => d.IdOrdenServicio == idOrden && d.Estado == estado).ToListAsync(cancellationToken);

    public Task<decimal> PrecioAsync(int idProducto, CancellationToken cancellationToken) =>
        context.Productos.AsNoTracking().Where(p => p.IdProducto == idProducto)
            .Select(p => p.PrecioDescuento ?? p.PrecioVenta).SingleAsync(cancellationToken);

    public Task<IReadOnlyList<PlazoProductoDto>> PlazosAsync(
        IReadOnlyCollection<int> productos, CancellationToken cancellationToken) =>
        context.PlazosDeProductosAsync(productos, cancellationToken);

    public void Agregar(OrdenServicioDetalleProducto repuesto) => context.OrdenServicioDetalleProductos.Add(repuesto);
}
