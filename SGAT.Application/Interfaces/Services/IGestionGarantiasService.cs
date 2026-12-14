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

    Task<int> RegistrarSolicitudAsync(RegistrarSolicitudGarantiaDto solicitud, CancellationToken cancellationToken = default);
    Task<int> RegistrarSolicitudSinGarantiaAsync(RegistrarSolicitudSinGarantiaDto solicitud, CancellationToken cancellationToken = default);
    Task<int> RegistrarSolicitudDeOrdenAsync(RegistrarSolicitudDeOrdenDto solicitud, CancellationToken cancellationToken = default);
    Task<int> RegistrarSolicitudConSoporteAsync(RegistrarSolicitudConSoporteDto solicitud, CancellationToken cancellationToken = default);
    // Da a la reclamación la garantía que faltaba, con su sustento. Si la entrega no está en SGAT, solo el Administrador.
    Task ReconocerGarantiaAsync(int id, ReconocerGarantiaDto reconocimiento, CancellationToken cancellationToken = default);
    Task AsignarTecnicoAsync(int id, AsignarTecnicoGarantiaDto asignacion, CancellationToken cancellationToken = default);
    Task DecidirCoberturaAsync(int id, DecidirCoberturaGarantiaDto decision, CancellationToken cancellationToken = default);
    Task VincularOrdenAsync(int id, VincularOrdenGarantiaDto vinculo, CancellationToken cancellationToken = default);
    Task RegistrarSuspensionAsync(int id, RegistrarSuspensionGarantiaDto suspension, CancellationToken cancellationToken = default);
    Task RegistrarCostosAsync(int id, RegistrarCostosAtencionDto costos, CancellationToken cancellationToken = default);
    Task RegistrarEntregaAsync(int id, RegistrarEntregaGarantiaDto entrega, CancellationToken cancellationToken = default);
    Task CerrarSolicitudAsync(int id, CerrarSolicitudGarantiaDto cierre, CancellationToken cancellationToken = default);
    Task<int> RegistrarReemplazoAsync(int id, RegistrarReemplazoGarantiaDto reemplazo, CancellationToken cancellationToken = default);

    Task RegistrarRecuperacionAsync(int id, RegistrarRecuperacionProveedorDto recuperacion, CancellationToken cancellationToken = default);

    // La unidad que el cliente entregó a cambio del reemplazo pasa a ser del negocio.
    Task RecibirUnidadReemplazadaAsync(int id, RecibirUnidadReemplazadaDto recibo, CancellationToken cancellationToken = default);

    // Solo el técnico asignado.
    Task RegistrarDiagnosticoAsync(int id, RegistrarDiagnosticoGarantiaDto diagnostico, CancellationToken cancellationToken = default);
    Task RegistrarResultadoAsync(int id, RegistrarResultadoGarantiaDto resultado, CancellationToken cancellationToken = default);

    Task RegistrarCostosAtencionAsync(int idOrden, RegistrarCostosAtencionDto costos, CancellationToken cancellationToken = default);
}
