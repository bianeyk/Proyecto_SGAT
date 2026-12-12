using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public sealed record OperacionGarantiaRegistrada(int RegistroId, string? ValoresNuevos);

// El caso de uso coordina ITransactionManager e IAppLockManager, valida las versiones y confirma al final.
public interface ICambiosGarantiasRepository
{
    Task<GarantiaProveedor?> CargarProveedorAsync(int id, CancellationToken cancellationToken = default);
    Task<GarantiaCliente?> CargarClienteAsync(int id, CancellationToken cancellationToken = default);
    Task<OrdenServicio?> CargarOrdenAsync(int id, CancellationToken cancellationToken = default);
    Task<Equipo?> CargarEquipoAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> TieneAtencionAbiertaAsync(int idGarantia, CancellationToken cancellationToken = default);
    Task<bool> EsAtencionVigenteAsync(OrdenServicio orden, CancellationToken cancellationToken = default);
    Task<LoteProducto?> CargarLoteAsync(int id, CancellationToken cancellationToken = default);
    Task<OperacionGarantiaRegistrada?> BuscarOperacionAsync(string clave, CancellationToken cancellationToken = default);
    Task<int?> ObtenerEquipoOriginalAsync(int idOrden, CancellationToken cancellationToken = default);
    Task<bool> EquipoCorrespondeAsync(int idEquipo, int idCliente, CancellationToken cancellationToken = default);

    void Agregar(GarantiaProveedor garantia);
    void Agregar(GarantiaCliente garantia);
    void Agregar(OrdenServicio orden);
    void Agregar(MovimientoInventario movimiento);
    void Agregar(Auditoria auditoria);

    // Envía los cambios al proveedor de datos dentro de la transacción del caso de uso.
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}
