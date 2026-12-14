using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Compras;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;

namespace SGAT.Application.Services.Inventario;

public sealed partial class CompraService(
    ICompraRepository compras, IEscritorInventario inventario, ITransactionManager transacciones,
    IAppLockManager bloqueos, IFechaServidorService fechaServidor) : ICompraService
{
    public const int MaximoLineas = 50;
    // Una compra más grande retendría demasiado tiempo los productos que otros están usando.
    private const int MaximoUnidades = 1000;
    private const int AntiguedadMaximaAnios = 5;
    private const int LongitudDocumento = 100;
    private const int LongitudMotivo = 180;

    public Task<PagedResult<CompraResumenDto>> ConsultarAsync(
        FiltroComprasDto filtro, CancellationToken cancellationToken = default) =>
        compras.ConsultarAsync(filtro with { Pagina = PaginacionHelper.NormalizarPagina(filtro.Pagina) }, cancellationToken);

    public Task<CompraDetalleDto?> DetalleAsync(int id, CancellationToken cancellationToken = default) =>
        compras.DetalleAsync(id, cancellationToken);

    public Task<IReadOnlyList<OpcionCompraDto>> ProveedoresAsync(bool soloActivos, CancellationToken cancellationToken = default) =>
        compras.ProveedoresAsync(soloActivos, cancellationToken);

    public Task<IReadOnlyList<OpcionCompraDto>> ProductosAsync(CancellationToken cancellationToken = default) =>
        compras.ProductosActivosAsync(cancellationToken);

    public async Task<int> RegistrarAsync(
        RegistrarCompraDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        Validar(dto, idUsuario);
        try
        {
            return await GuardarAsync(dto, idUsuario, cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException(DatabaseErrorHelper.IsUniqueConstraintViolation(ex)
                ? "Esta compra ya se registró. Consúltala en la lista."
                : "No se pudo guardar la compra. Revisa los datos e inténtalo de nuevo.", ex);
        }
    }

    private async Task<int> GuardarAsync(RegistrarCompraDto dto, string idUsuario, CancellationToken cancellationToken)
    {
        await using var transaccion = await transacciones.BeginTransactionAsync();
        // Va antes que los de productos, que toma el escritor.
        await bloqueos.TomarAsync($"compra:proveedor:{dto.IdProveedor}");
        if (await compras.DeOperacionAsync(dto.Operacion, cancellationToken) is { } anterior)
        {
            if (!EsLaMisma(anterior, dto)) throw new InvalidOperationException(
                "Esta compra ya se registró con otros datos. Consúltala antes de continuar.");
            // El escritor compara garantía, llegada y seriales con las unidades que ya creó.
            await inventario.RecibirCompraAsync(Unidades(anterior, dto), Contexto(anterior, dto, idUsuario), cancellationToken);
            return anterior.IdCompra;
        }

        ValidarFechas(dto, await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken));
        await ComprobarAsync(dto, cancellationToken);
        var compra = Construir(dto, idUsuario);
        await compras.AgregarAsync(compra, cancellationToken);
        await inventario.RecibirCompraAsync(Unidades(compra, dto), Contexto(compra, dto, idUsuario), cancellationToken);
        await transaccion.CommitAsync();
        return compra.IdCompra;
    }

    private static ContextoInventarioDto Contexto(Compra compra, RegistrarCompraDto dto, string idUsuario) =>
        new(dto.Operacion, idUsuario, $"Compra {compra.IdCompra}, documento {compra.NumFactura}");

    private static Compra Construir(RegistrarCompraDto dto, string idUsuario) => new()
    {
        IdProveedor = dto.IdProveedor, IdUsuario = idUsuario, NumFactura = dto.Documento.Trim(),
        FechaCompra = dto.FechaCompra.Date, Total = dto.Lineas.Sum(l => l.Cantidad * l.CostoUnitario),
        Observaciones = Opcional(dto.Observaciones),
        Detalles = dto.Lineas.Select(l => new CompraDetalle
        { IdProducto = l.IdProducto, Cantidad = l.Cantidad, CostoUnitario = l.CostoUnitario }).ToList()
    };

    // La lista conserva el orden en que se armó, que es el de las líneas del formulario.
    private static List<UnidadesCompradasDto> Unidades(Compra compra, RegistrarCompraDto dto) =>
        compra.Detalles.Zip(dto.Lineas, (detalle, linea) => new UnidadesCompradasDto(
            detalle.IdCompraDetalle, linea.GarantiaDias, dto.FechaLlegada.Date, linea.SerialesFabricante)).ToList();

    private static string? Opcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static bool EsLaMisma(Compra compra, RegistrarCompraDto dto) =>
        compra.IdProveedor == dto.IdProveedor && compra.NumFactura == dto.Documento.Trim()
        && compra.FechaCompra == dto.FechaCompra.Date && compra.Observaciones == Opcional(dto.Observaciones)
        && compra.Detalles.Select(d => (d.IdProducto, d.Cantidad, d.CostoUnitario))
            .SequenceEqual(dto.Lineas.Select(l => (l.IdProducto, l.Cantidad, l.CostoUnitario)));

    private async Task ComprobarAsync(RegistrarCompraDto dto, CancellationToken cancellationToken)
    {
        if (!await compras.ProveedorActivoAsync(dto.IdProveedor, cancellationToken))
            throw new ArgumentException("Selecciona un proveedor activo.");
        if (await compras.DocumentoExisteAsync(dto.IdProveedor, dto.Documento.Trim(), cancellationToken))
            throw new InvalidOperationException($"Ya hay una compra de ese proveedor con el documento {dto.Documento.Trim()}.");
        var activos = (await compras.ProductosActivosAsync(cancellationToken)).Select(p => p.Id).ToHashSet();
        if (dto.Lineas.Any(l => !activos.Contains(l.IdProducto)))
            throw new ArgumentException("Selecciona un producto activo en cada línea.");
        if (await compras.SerialFabricanteExistenteAsync(SerialesPorProducto(dto), cancellationToken) is { } repetido)
            throw new InvalidOperationException($"El serial de fábrica {repetido} ya está registrado para ese producto.");
    }

    private static List<(int IdProducto, string Serial)> SerialesPorProducto(RegistrarCompraDto dto) =>
        dto.Lineas.SelectMany(l => l.SerialesFabricante.Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => (l.IdProducto, s!.Trim().ToUpperInvariant()))).ToList();

    private static void Validar(RegistrarCompraDto dto, string idUsuario)
    {
        if (dto.Operacion == Guid.Empty || string.IsNullOrWhiteSpace(idUsuario))
            throw new ArgumentException("No se pudo identificar la compra. Vuelve a abrir el formulario.");
        if (string.IsNullOrWhiteSpace(dto.Documento) || dto.Documento.Trim().Length > LongitudDocumento)
            throw new ArgumentException($"Escribe el número del documento del proveedor, de máximo {LongitudDocumento} caracteres.");
        if (dto.Lineas.Count is < 1 or > MaximoLineas)
            throw new ArgumentException($"La compra debe tener entre 1 y {MaximoLineas} líneas.");
        foreach (var linea in dto.Lineas) ValidarLinea(linea);
        if (dto.Lineas.Sum(l => l.Cantidad) > MaximoUnidades)
            throw new ArgumentException($"Una compra admite máximo {MaximoUnidades} unidades. Regístrala en varias.");
        var deFabrica = SerialesPorProducto(dto);
        if (deFabrica.Distinct().Count() != deFabrica.Count)
            throw new ArgumentException("Hay un serial de fábrica repetido en el mismo producto.");
    }

    private static void ValidarLinea(LineaCompraDto linea)
    {
        if (linea.Cantidad is < 1 or > EscritorInventario.MaximoPorLinea)
            throw new ArgumentException($"La cantidad de cada línea debe estar entre 1 y {EscritorInventario.MaximoPorLinea}.");
        if (!ImporteAttribute.EsImporte(linea.CostoUnitario) || linea.CostoUnitario > 99999999.99m)
            throw new ArgumentException("El costo debe estar entre 0 y 99.999.999,99, con máximo dos decimales.");
        if (linea.SerialesFabricante.Count > linea.Cantidad || linea.SerialesFabricante.Any(s => s?.Trim().Length > 150))
            throw new ArgumentException("Hay más seriales de fábrica que unidades, o alguno supera 150 caracteres.");
    }

    private static void ValidarFechas(RegistrarCompraDto dto, DateTime ahora)
    {
        if (dto.FechaCompra.Date > ahora.Date || dto.FechaCompra.Date < ahora.Date.AddYears(-AntiguedadMaximaAnios))
            throw new ArgumentException($"La fecha de la compra debe estar entre hace {AntiguedadMaximaAnios} años y hoy.");
        if (dto.FechaLlegada.Date < dto.FechaCompra.Date || dto.FechaLlegada.Date > ahora.Date)
            throw new ArgumentException("La fecha de llegada debe estar entre la fecha de la compra y hoy.");
    }
}
