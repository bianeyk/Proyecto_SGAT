using SGAT.Application.DTOs.Paginacion;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Inventario;

public enum SituacionExistencias
{
    Todas,
    StockBajo,
    ConDiferencias,
    GarantiaPorVencer,
    PorDecidir
}

public sealed record FiltroExistenciasDto(string? Termino, SituacionExistencias Situacion, int Pagina);

// Actual y Reservado son el saldo guardado. Las unidades son lo que hay de verdad: si no coinciden, hay una diferencia.
public sealed record ExistenciaProductoDto
{
    public int IdProducto { get; init; }
    public string Nombre { get; init; } = "";
    public string? Codigo { get; init; }
    public bool Activo { get; init; }
    public int Actual { get; init; }
    public int Reservado { get; init; }
    public int Minimo { get; init; }
    public int UnidadesActuales { get; init; }
    public int UnidadesReservadas { get; init; }
    public int PorVencer { get; init; }
    // Defectuosas o en revisión, en el local.
    public int PorDecidir { get; init; }
    public decimal ValorDisponible { get; init; }
    public decimal ValorNoDisponible { get; init; }
    public int Disponible => Actual - Reservado;
    public bool StockBajo => Activo && Minimo > 0 && Actual <= Minimo;
    public bool TieneDiferencia => Actual != UnidadesActuales || Reservado != UnidadesReservadas;
}

// Valor de las unidades propias a su costo de compra. Lo no disponible: reservado, defectuoso, en revisión o en el proveedor.
public sealed record ResumenExistenciasDto(
    decimal ValorDisponible, decimal ValorNoDisponible, int StockBajo, int ConDiferencias, int PorVencer, int PorDecidir);

public sealed record FiltroProductoExistenciasDto(
    int IdProducto, string? Serial, EstadoLoteProductoEnum? Estado, TipoMovimientoEnum? Tipo, int PaginaUnidades, int PaginaMovimientos);

public sealed record ProductoExistenciasDto(
    ExistenciaProductoDto Producto, PagedResult<UnidadExistenciaDto> Unidades, PagedResult<MovimientoExistenciaDto> Movimientos);

public sealed record UnidadExistenciaDto(
    int IdLoteProducto, string? Serial, string? SerialFabricante, EstadoLoteProductoEnum? Estado, CustodiaLoteProductoEnum? Custodia,
    DateTime FechaIngreso, DateTime? FinGarantiaProveedor, decimal Costo, int? IdCompra);

public sealed record MovimientoExistenciaDto(
    int Id, DateTime Fecha, TipoMovimientoEnum Tipo, string? Serial, int Cantidad, int? SaldoAnterior, int? SaldoNuevo,
    decimal? Costo, string? Usuario, string? Motivo, int? IdCompra, int? IdFactura, string? NumeroFactura,
    int? IdOrdenServicio, string? CodigoOrden, int? IdReclamo);
