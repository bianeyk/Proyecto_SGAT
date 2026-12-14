using SGAT.Application.DTOs.Garantias;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Interfaces.Repositories;

public sealed record OperacionGarantiaRegistrada(int RegistroId, string? ValoresNuevos);

// El caso de uso coordina ITransactionManager e IAppLockManager, valida las versiones y confirma al final.
public interface ICambiosGarantiasRepository
{
    Task<GarantiaProveedor?> CargarProveedorAsync(int id, CancellationToken cancellationToken = default);
    Task<GarantiaCliente?> CargarClienteAsync(int id, CancellationToken cancellationToken = default);
    Task<OrdenServicio?> CargarOrdenAsync(int id, CancellationToken cancellationToken = default);
    Task<Equipo?> CargarEquipoAsync(int id, CancellationToken cancellationToken = default);
    Task<SolicitudGarantia?> CargarSolicitudAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> TieneSolicitudAbiertaAsync(int idGarantia, CancellationToken cancellationToken = default);
    // Otra reclamación ya usa ese documento, o ya dio una garantía con él. La referencia va sin separadores.
    Task<bool> SoporteUsadoAsync(SolicitudGarantia solicitud, string referencia, CancellationToken cancellationToken = default);
    // El documento es una factura o una orden que SGAT ya tiene. La referencia va sin separadores.
    Task<bool> DocumentoDeSgatAsync(string referencia, CancellationToken cancellationToken = default);
    Task<bool> EsTecnicoActivoAsync(string idUsuario, CancellationToken cancellationToken = default);
    Task<string?> NombreUsuarioAsync(string idUsuario, CancellationToken cancellationToken = default);
    // Falso si el equipo está en una orden sin entregar o en otra reclamación sin entregar.
    Task<bool> EquipoSinOtraAtencionAsync(int idEquipo, int idSolicitud, CancellationToken cancellationToken = default);
    Task<OrdenServicio?> BuscarOrdenAsync(string codigo, CancellationToken cancellationToken = default);
    Task<bool> OrdenVinculadaAsync(int idOrden, CancellationToken cancellationToken = default);
    // Factura vigente, pagos o crédito.
    Task<bool> OrdenConCobrosAsync(int idOrden, CancellationToken cancellationToken = default);
    Task<VinculosSolicitudDto> ConsultarVinculosAsync(int idSolicitud, CancellationToken cancellationToken = default);
    // Las unidades de esos reclamos. Sirve para bloquearlas antes de leerlos.
    Task<IReadOnlyList<int>> UnidadesDeReclamosAsync(IReadOnlyCollection<int> reclamos, CancellationToken cancellationToken = default);
    Task<bool> EsReemplazoDeOtroReclamoAsync(int idLoteProducto, int idReclamo, CancellationToken cancellationToken = default);
    // Si la unidad le llegó al cliente instalada en una orden, y no vendida.
    Task<bool> SalioEnOrdenAsync(int idLoteProducto, CancellationToken cancellationToken = default);
    Task<OperacionGarantiaRegistrada?> BuscarOperacionAsync(string clave, CancellationToken cancellationToken = default);
    Task<int?> ObtenerEquipoOriginalAsync(int idOrden, CancellationToken cancellationToken = default);
    Task<bool> EquipoCorrespondeAsync(int idEquipo, int idCliente, CancellationToken cancellationToken = default);

    void Agregar(GarantiaProveedor garantia);
    void Agregar(GarantiaCliente garantia);
    void Agregar(SolicitudGarantia solicitud);
    void Agregar(MovimientoInventario movimiento);
    void Agregar(Auditoria auditoria);

    // Envía los cambios al proveedor de datos dentro de la transacción del caso de uso.
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}
