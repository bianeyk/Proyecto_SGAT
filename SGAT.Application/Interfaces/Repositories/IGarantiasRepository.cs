using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.Interfaces.Repositories;

public interface IGarantiasRepository
{
    Task<PagedResult<GarantiaProveedorResumenDto>> BuscarProveedorAsync(
        FiltroGarantiasProveedorDto filtro, CancellationToken cancellationToken = default);
    Task<GarantiaProveedorDetalleDto?> ObtenerProveedorAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> TieneReclamoAbiertoAsync(int idLoteProducto, CancellationToken cancellationToken = default);
    Task<PagedResult<CostoReclamoProveedorDto>> ConsultarCostosProveedorAsync(
        FiltroGarantiasProveedorDto filtro, CancellationToken cancellationToken = default);
    Task<PagedResult<GarantiaClienteResumenDto>> BuscarClienteAsync(
        FiltroGarantiasClienteDto filtro, CancellationToken cancellationToken = default);
    Task<GarantiaClienteDetalleDto?> ObtenerClienteAsync(int id, CancellationToken cancellationToken = default);
    Task<GarantiaClienteDetalleDto?> ObtenerRenovacionAsync(
        int idGarantiaAnterior, CancellationToken cancellationToken = default);
    // Null si la unidad no se reemplazó, o si la solicitud no terminó en un reemplazo.
    Task<SustitucionGarantiaDto?> SustitucionDeUnidadAsync(int idLoteProducto, CancellationToken cancellationToken = default);
    Task<SustitucionGarantiaDto?> SustitucionDeSolicitudAsync(int idSolicitud, CancellationToken cancellationToken = default);
    Task<PagedResult<AtencionGarantiaResumenDto>> BuscarAtencionesAsync(
        FiltroAtencionesGarantiaDto filtro, CancellationToken cancellationToken = default);
    Task<AtencionGarantiaDetalleDto?> ObtenerAtencionAsync(int idOrdenServicio, CancellationToken cancellationToken = default);
    Task<PagedResult<SolicitudGarantiaResumenDto>> BuscarSolicitudesAsync(
        FiltroSolicitudesGarantiaDto filtro, CancellationToken cancellationToken = default);
    Task<SolicitudGarantiaDetalleDto?> ObtenerSolicitudAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LineaFacturadaDto>> ConsultarLineasFacturaAsync(int idFactura, CancellationToken cancellationToken = default);
    Task<OrdenReclamableDto?> ConsultarOrdenReclamableAsync(int idOrden, CancellationToken cancellationToken = default);
    Task<OrigenReclamacionDto> BuscarOrigenAsync(string texto, CancellationToken cancellationToken = default);
    Task<ClienteReclamanteDto?> ConsultarReclamanteAsync(int idCliente, CancellationToken cancellationToken = default);
    // Las facturas vigentes de lo que se reclama, por su número o por su orden.
    Task<IReadOnlyList<DeudaGarantiaDto>> ConsultarDeudaAsync(int? idFactura, int? idOrden, CancellationToken cancellationToken = default);
    Task<AvanceOrdenGarantiaDto?> ConsultarAvanceOrdenAsync(int idOrden, CancellationToken cancellationToken = default);
    // Las que el Administrador ingresó después de enviar la unidad reclamada. Otra de bodega no es una reposición del proveedor.
    Task<IReadOnlyList<int>> UnidadesNuevasDelReclamoAsync(int idReclamo, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventoGarantiaDto>> ConsultarEventosProveedorAsync(int idReclamo, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventoGarantiaDto>> ConsultarEventosAsync(int idSolicitud, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TecnicoGarantiaDto>> ConsultarTecnicosAsync(CancellationToken cancellationToken = default);
    Task<EconomiaOrdenGarantiaDto> ConsultarEconomiaOrdenAsync(int idOrdenServicio, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SuspensionGarantiaDto>> ConsultarSuspensionesAsync(
        int idGarantiaCliente, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SuspensionGarantiaDto>> ConsultarSuspensionesAsync(
        IReadOnlyCollection<int> idsGarantias, CancellationToken cancellationToken = default);
}
