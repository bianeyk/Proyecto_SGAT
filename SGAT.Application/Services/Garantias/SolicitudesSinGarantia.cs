using SGAT.Application.DTOs.Garantias;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Reclamación de algo facturado que no tiene garantía registrada (ventas anteriores a SGAT o incompletas).
// Se recibe y se diagnostica igual. Para aprobarla, el Administrador reconoce la garantía y dice en qué se basa.
public sealed partial class GestionGarantiasService
{
    public Task<int> RegistrarSolicitudSinGarantiaAsync(RegistrarSolicitudSinGarantiaDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var clave = ClaveOperacion("solicitud-linea", dto.Operacion);
        var huella = HuellaSolicitud(new { dto.IdFacturaDetalle, dto.IdEquipo, dto.FallaReportada, dto.EstadoFisico, dto.Accesorios });
        return EjecutarAsync([BloqueoOrden.Factura(dto.IdFactura), $"garantias:operacion:{clave}"], async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct) is int existente)
                return existente;
            var linea = await LineaAsync(dto.IdFactura, dto.IdFacturaDetalle, ct);
            Exigir(linea.Impedimento is null, linea.Impedimento ?? "");
            Exigir(linea.IdOrden.HasValue || dto.IdEquipo is null, "Una venta directa se recibe sin equipo.");
            var idEquipo = linea.IdOrden is int orden ? await EquipoDeOrdenAsync(orden, linea.IdCliente, dto.IdEquipo, ct) : null;
            var solicitud = ConstruirSolicitud(dto, idEquipo is int id ? Existente(await cambios.CargarEquipoAsync(id, ct)) : null);
            solicitud.IdFacturaDetalle = linea.IdFacturaDetalle;
            return await GuardarRecepcionAsync(solicitud, clave, huella, ct);
        }, ct);
    }

    private async Task<LineaFacturadaDto> LineaAsync(int idFactura, int idDetalle, CancellationToken ct)
        => Existente((await consultas.ConsultarLineasFacturaAsync(idFactura, ct)).SingleOrDefault(l => l.IdFacturaDetalle == idDetalle));

    public async Task ReconocerGarantiaAsync(int id, ReconocerGarantiaDto dto, CancellationToken ct = default)
    {
        _ = Actor;
        Exigir(contexto.EsAdministrador, "Solo el Administrador reconoce una garantía que no estaba registrada.");
        Validar(dto);
        var leida = Existente(await EjecutarConManejoPersistenciaAsync(() => consultas.ObtenerSolicitudAsync(id, ct)));
        await EjecutarAsync([BloqueoOrden.Factura(leida.IdFactura), $"garantias:solicitud:{id}"], async () =>
        {
            var solicitud = await CargarSolicitudVersionadaAsync(id, dto.Version, ct);
            Exigir(solicitud.IdGarantiaCliente is null && solicitud.Decision == CoberturaGarantiaEnum.PENDIENTE,
                "Solo se reconoce la garantía de una solicitud sin decidir que no la tenga.");
            var linea = await LineaAsync(leida.IdFactura, solicitud.IdFacturaDetalle, ct);
            if (linea.ConGarantia)
                VincularGarantia(solicitud, linea, dto.Sustento.Trim());
            else
                await CrearReconocidaAsync(solicitud, linea, dto, ct);
            return true;
        }, ct);
    }

    // La garantía se registró después de recibir la reclamación, por ejemplo al vincular la factura con su orden.
    private void VincularGarantia(SolicitudGarantia solicitud, LineaFacturadaDto linea, string sustento)
    {
        Exigir(linea.IdGarantiaLibre.HasValue, "Las garantías de esta línea ya tienen su propia solicitud.");
        solicitud.IdGarantiaCliente = linea.IdGarantiaLibre;
        Anotar(solicitud, "Garantía vinculada", $"La línea ya tenía la garantía #{linea.IdGarantiaLibre}. {sustento}");
    }

    private async Task CrearReconocidaAsync(
        SolicitudGarantia solicitud, LineaFacturadaDto linea, ReconocerGarantiaDto dto, CancellationToken ct)
    {
        // Lo que SGAT ya sabe no se cambia.
        Exigir(linea.FechaEntrega is null || dto.FechaEntrega is null, "La fecha de entrega ya está registrada y no se cambia.");
        Exigir(linea.GarantiaDias <= 0 || dto.GarantiaDias is null, "La factura ya dice los días de garantía y no se cambian.");
        var dias = linea.GarantiaDias > 0 ? linea.GarantiaDias : dto.GarantiaDias ?? 0;
        Exigir(dias > 0, "Indica los días de garantía que se ofrecieron.");
        var entrega = linea.FechaEntrega ?? FechaEfectiva(dto.FechaEntrega);
        Exigir(entrega <= solicitud.FechaRecepcion, "La entrega no puede ser posterior a la recepción de esta solicitud.");
        var garantia = new GarantiaCliente
        {
            IdFacturaDetalle = linea.IdFacturaDetalle, IdLoteProducto = linea.IdLoteProducto, IdOrdenServicioOrigen = linea.IdOrden,
            NumeroUnidad = linea.IdLoteProducto is null ? linea.UltimaUnidad + 1 : null,
            FechaInicio = entrega, GarantiaDias = dias, Estado = EstadoGarantiaEnum.ACTIVA, Observaciones = dto.Sustento.Trim()
        };
        cambios.Agregar(garantia);
        await cambios.GuardarCambiosAsync(ct);
        solicitud.IdGarantiaCliente = garantia.IdGarantiaCliente;
        Anotar(solicitud, "Garantía reconocida", $"Entrega: {entrega:dd/MM/yyyy}{Origen(linea.FechaEntrega.HasValue)}. "
            + $"Plazo: {dias} días{Origen(linea.GarantiaDias > 0)}. Sustento: {garantia.Observaciones}");
    }

    private static string Origen(bool registrado) => registrado ? " (registro de SGAT)" : " (indicado por el Administrador)";
}
