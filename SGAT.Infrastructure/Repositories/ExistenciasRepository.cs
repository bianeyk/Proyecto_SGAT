using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class ExistenciasRepository(ApplicationDbContext context) : IExistenciasRepository
{
    private const int Tamano = PaginacionHelper.TamanoPredeterminado;

    // Del negocio, estén donde estén. Excluye lo vendido, lo consumido, lo dado de baja y lo del cliente.
    private static readonly Expression<Func<LoteProducto, bool>> EsPropia = l =>
        l.EsIndividualizado && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
        && l.Estado != EstadoLoteProductoEnum.VENDIDO && l.Estado != EstadoLoteProductoEnum.CONSUMIDO
        && l.Estado != EstadoLoteProductoEnum.BAJA;

    // La misma regla con la que el escritor de inventario compara el saldo.
    private static readonly Expression<Func<LoteProducto, bool>> EsDisponible = l =>
        l.EsIndividualizado && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
        && l.Custodia == CustodiaLoteProductoEnum.LOCAL && l.Estado == EstadoLoteProductoEnum.DISPONIBLE;

    private static readonly Expression<Func<LoteProducto, bool>> EsReservada = l =>
        l.EsIndividualizado && l.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
        && l.Custodia == CustodiaLoteProductoEnum.LOCAL && l.Estado == EstadoLoteProductoEnum.RESERVADO;

    public async Task<PagedResult<ExistenciaProductoDto>> ConsultarAsync(
        FiltroExistenciasDto filtro, DateTime hoy, DateTime limite, CancellationToken cancellationToken)
    {
        var consulta = Visibles(hoy, limite);
        if (filtro.Termino is { } termino)
            consulta = consulta.Where(p => p.Nombre.Contains(termino) || (p.Codigo != null && p.Codigo.Contains(termino)));
        consulta = EnSituacion(consulta, filtro.Situacion);
        var total = await consulta.CountAsync(cancellationToken);
        return new()
        {
            TotalCount = total,
            Items = await consulta.OrderBy(p => p.Nombre).ThenBy(p => p.IdProducto)
                .Skip((PaginacionHelper.PaginaExistente(filtro.Pagina, total) - 1) * Tamano).Take(Tamano).ToListAsync(cancellationToken)
        };
    }

    public async Task<ResumenExistenciasDto> ResumenAsync(DateTime hoy, DateTime limite, CancellationToken cancellationToken)
    {
        var propias = context.LotesProducto.AsNoTracking().Where(EsPropia);
        var total = await propias.SumAsync(l => l.CostoUnitario, cancellationToken);
        var disponible = await propias.Where(EsDisponible).SumAsync(l => l.CostoUnitario, cancellationToken);
        Task<int> Contar(SituacionExistencias situacion) =>
            EnSituacion(Visibles(hoy, limite), situacion).CountAsync(cancellationToken);
        return new(disponible, total - disponible, await Contar(SituacionExistencias.StockBajo),
            await Contar(SituacionExistencias.ConDiferencias), await Contar(SituacionExistencias.GarantiaPorVencer));
    }

    public Task<ExistenciaProductoDto?> ProductoAsync(
        int idProducto, DateTime hoy, DateTime limite, CancellationToken cancellationToken) =>
        Existencias(context.Productos.AsNoTracking().Where(p => p.IdProducto == idProducto), hoy, limite)
            .SingleOrDefaultAsync(cancellationToken);

    // Un producto inactivo sigue apareciendo mientras conserve saldo o unidades propias.
    private IQueryable<ExistenciaProductoDto> Visibles(DateTime hoy, DateTime limite) =>
        Existencias(context.Productos.AsNoTracking().Where(p =>
            p.Activo || p.StockActual != 0 || p.StockReservado != 0 || p.Lotes.AsQueryable().Any(EsPropia)), hoy, limite);

    private static IQueryable<ExistenciaProductoDto> Existencias(IQueryable<Producto> productos, DateTime hoy, DateTime limite) =>
        productos.Select(p => new ExistenciaProductoDto
        {
            IdProducto = p.IdProducto, Nombre = p.Nombre, Codigo = p.Codigo, Activo = p.Activo,
            Actual = p.StockActual, Reservado = p.StockReservado, Minimo = p.StockMinimo,
            UnidadesActuales = p.Lotes.AsQueryable().Count(EsDisponible) + p.Lotes.AsQueryable().Count(EsReservada),
            UnidadesReservadas = p.Lotes.AsQueryable().Count(EsReservada),
            PorVencer = p.Lotes.AsQueryable().Where(EsPropia)
                .Count(l => l.FechaFinGarantiaProveedor >= hoy && l.FechaFinGarantiaProveedor < limite),
            ValorDisponible = p.Lotes.AsQueryable().Where(EsDisponible).Sum(l => l.CostoUnitario),
            ValorNoDisponible = p.Lotes.AsQueryable().Where(EsPropia).Sum(l => l.CostoUnitario)
                - p.Lotes.AsQueryable().Where(EsDisponible).Sum(l => l.CostoUnitario)
        });

    // Las mismas reglas de StockBajo y TieneDiferencia, escritas para que las resuelva la base.
    private static IQueryable<ExistenciaProductoDto> EnSituacion(
        IQueryable<ExistenciaProductoDto> consulta, SituacionExistencias situacion) => situacion switch
    {
        SituacionExistencias.StockBajo => consulta.Where(p => p.Activo && p.Minimo > 0 && p.Actual <= p.Minimo),
        SituacionExistencias.ConDiferencias => consulta.Where(p =>
            p.Actual != p.UnidadesActuales || p.Reservado != p.UnidadesReservadas),
        SituacionExistencias.GarantiaPorVencer => consulta.Where(p => p.PorVencer > 0),
        _ => consulta
    };

    public async Task<PagedResult<UnidadExistenciaDto>> UnidadesAsync(
        FiltroProductoExistenciasDto filtro, CancellationToken cancellationToken)
    {
        var consulta = context.LotesProducto.AsNoTracking().Where(l => l.IdProducto == filtro.IdProducto);
        if (filtro.Estado is { } estado) consulta = consulta.Where(l => l.Estado == estado);
        if (filtro.Serial is { } serial)
            consulta = consulta.Where(l => (l.Serial != null && l.Serial.Contains(serial))
                || (l.SerialFabricante != null && l.SerialFabricante.Contains(serial)));
        var total = await consulta.CountAsync(cancellationToken);
        return new()
        {
            TotalCount = total,
            Items = await consulta.OrderBy(l => l.FechaIngreso).ThenBy(l => l.IdLoteProducto)
                .Skip((PaginacionHelper.PaginaExistente(filtro.PaginaUnidades, total) - 1) * Tamano).Take(Tamano)
                .Select(l => new UnidadExistenciaDto(l.Serial, l.SerialFabricante, l.Estado, l.Custodia, l.FechaIngreso,
                    l.FechaFinGarantiaProveedor, l.CostoUnitario, l.CompraDetalle == null ? null : (int?)l.CompraDetalle.IdCompra))
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<PagedResult<MovimientoExistenciaDto>> MovimientosAsync(
        FiltroProductoExistenciasDto filtro, CancellationToken cancellationToken)
    {
        var consulta = context.MovimientosInventario.AsNoTracking().Where(m => m.IdProducto == filtro.IdProducto);
        if (filtro.Tipo is { } tipo) consulta = consulta.Where(m => m.Tipo == tipo);
        if (filtro.Serial is { } serial)
            consulta = consulta.Where(m => m.LoteProducto != null
                && ((m.LoteProducto.Serial != null && m.LoteProducto.Serial.Contains(serial))
                    || (m.LoteProducto.SerialFabricante != null && m.LoteProducto.SerialFabricante.Contains(serial))));
        var total = await consulta.CountAsync(cancellationToken);
        return new()
        {
            TotalCount = total,
            Items = await consulta.OrderByDescending(m => m.IdMovimientoInventario)
                .Skip((PaginacionHelper.PaginaExistente(filtro.PaginaMovimientos, total) - 1) * Tamano).Take(Tamano)
                .Select(m => new MovimientoExistenciaDto(m.CreatedAt, m.Tipo, m.LoteProducto!.Serial, m.Cantidad,
                    m.StockAnterior, m.StockNuevo, m.CostoUnitarioAplicado,
                    m.Usuario == null ? null : m.Usuario.NombreCompleto == "" ? m.Usuario.UserName : m.Usuario.NombreCompleto,
                    m.Observacion,
                    m.Tipo == TipoMovimientoEnum.COMPRA ? (int?)m.LoteProducto.CompraDetalle!.IdCompra : null,
                    (int?)m.FacturaDetalle!.IdFactura, m.FacturaDetalle.Factura.NumeroFactura,
                    m.IdOrdenServicio, m.OrdenServicio!.Codigo))
                .ToListAsync(cancellationToken)
        };
    }
}
