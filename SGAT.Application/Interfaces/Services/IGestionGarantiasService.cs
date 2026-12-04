using SGAT.Application.DTOs.Garantias;

namespace SGAT.Application.Interfaces.Services;

// La implementación deberá obtener actor y permisos del contexto autenticado del servidor.
public interface IGestionGarantiasService
{
    Task<int> RegistrarReclamoAsync(RegistrarReclamoProveedorDto reclamo, CancellationToken cancellationToken = default);
    Task<Guid> EnviarAsync(AgruparEnvioProveedorDto envio, CancellationToken cancellationToken = default);
    Task AnularAsync(int id, AnularReclamoProveedorDto anulacion, CancellationToken cancellationToken = default);
    Task RegistrarProcesoAsync(int id, RegistrarProcesoProveedorDto proceso, CancellationToken cancellationToken = default);
    Task RegistrarRespuestaAsync(int id, RegistrarRespuestaProveedorDto respuesta, CancellationToken cancellationToken = default);
    Task RegistrarRecepcionAsync(int id, RegistrarRecepcionProveedorDto recepcion, CancellationToken cancellationToken = default);
    Task RegistrarDestinoAsync(int id, RegistrarDestinoProveedorDto destino, CancellationToken cancellationToken = default);
    Task RegistrarTransporteAgrupadoAsync(RegistrarTransporteAgrupadoDto transporte, CancellationToken cancellationToken = default);

    Task<int> RegistrarAtencionAsync(RegistrarAtencionGarantiaDto atencion, CancellationToken cancellationToken = default);
    Task DecidirCoberturaAsync(int idOrden, DecidirCoberturaGarantiaDto decision, CancellationToken cancellationToken = default);
    Task RegistrarSuspensionAsync(int idOrden, RegistrarSuspensionGarantiaDto suspension, CancellationToken cancellationToken = default);
    Task RegistrarEntregaAsync(int idOrden, RegistrarEntregaGarantiaDto entrega, CancellationToken cancellationToken = default);
    Task<int> RegistrarReemplazoAsync(int idOrden, RegistrarReemplazoGarantiaDto reemplazo, CancellationToken cancellationToken = default);
    Task RegistrarDefectoAsync(RegistrarProductoDefectuosoDto defecto, CancellationToken cancellationToken = default);
    Task IniciarRevisionAsync(RegistrarProductoDefectuosoDto unidad, CancellationToken cancellationToken = default);
    Task RecuperarUnidadAsync(RegistrarProductoDefectuosoDto unidad, CancellationToken cancellationToken = default);
    Task DarDeBajaAsync(RegistrarProductoDefectuosoDto unidad, CancellationToken cancellationToken = default);
    Task RegistrarCostosAtencionAsync(int idOrden, RegistrarCostosAtencionDto costos, CancellationToken cancellationToken = default);
}
