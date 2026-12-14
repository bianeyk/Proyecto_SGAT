using SGAT.Application.DTOs;
using System.Text.Json;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Reclamación del cliente, de la recepción al cierre. Todas sus fechas van en hora de Colombia.
// RECIBIDA -> EN_EVALUACION (con técnico) -> EN_GESTION (aprobada) -> LISTA_ENTREGA -> CERRADA.
public sealed partial class GestionGarantiasService
{
    private const string TablaSolicitudes = "SolicitudesGarantia";

    public Task<int> RegistrarSolicitudAsync(RegistrarSolicitudGarantiaDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var clave = ClaveOperacion("solicitud", dto.Operacion);
        var huella = HuellaSolicitud(new { dto.IdGarantiaCliente, dto.IdEquipo, dto.FallaReportada, dto.EstadoFisico, dto.Accesorios });
        return RecibirAsync([$"garantias:cliente:{dto.IdGarantiaCliente}"], clave, huella, async () =>
        {
            var detalle = Existente(await consultas.ObtenerClienteAsync(dto.IdGarantiaCliente, ct));
            Exigir(detalle.Garantia.Estado is not (EstadoGarantiaEnum.ANULADA or EstadoGarantiaEnum.SUSTITUIDA),
                "La cobertura está anulada o sustituida. Consulta la garantía vigente.");
            Exigir(!await cambios.TieneSolicitudAbiertaAsync(dto.IdGarantiaCliente, ct),
                "La cobertura ya tiene una reclamación abierta.");
            var idEquipo = await ResolverEquipoAsync(detalle, dto.IdEquipo, ct);
            var solicitud = await ConstruirSolicitudAsync(dto, detalle.Garantia.IdCliente, idEquipo, ct);
            solicitud.IdFacturaDetalle = detalle.Garantia.IdFacturaDetalle;
            solicitud.IdGarantiaCliente = dto.IdGarantiaCliente;
            return solicitud;
        }, ct);
    }

    private Task<int> RecibirAsync(
        string[] recursos, string clave, string huella, Func<Task<SolicitudGarantia>> construir, CancellationToken ct)
        => EjecutarAsync([.. recursos, $"garantias:operacion:{clave}"], async () =>
            await BuscarReintentoAsync(clave, huella, ct) ?? await GuardarRecepcionAsync(await construir(), clave, huella, ct), ct);

    private async Task<int> GuardarRecepcionAsync(SolicitudGarantia solicitud, string clave, string huella, CancellationToken ct)
    {
        await SituarEquipoAsync(solicitud, EstadosServicioSistema.Recibido, ct);
        cambios.Agregar(solicitud);
        return await GuardarAltaAsync(() => solicitud.IdSolicitudGarantia, TablaSolicitudes, clave, new
        {
            Evento = solicitud.IdGarantiaCliente is null ? "Recepción sin garantía registrada" : "Recepción",
            Detalle = $"Falla: {solicitud.FallaReportada}. Estado físico: {solicitud.EstadoFisico}. " +
                $"Accesorios: {solicitud.Accesorios ?? "ninguno"}."
                + (solicitud.TipoSoporte is { } soporte ? $" Soporte: {soporte.Texto()} {solicitud.ReferenciaSoporte}." : ""),
            HuellaSolicitud = huella, solicitud.Codigo, solicitud.IdCliente, solicitud.IdFacturaDetalle,
            solicitud.IdOrdenServicioOrigen, solicitud.IdGarantiaCliente, solicitud.IdEquipo
        }, ct);
    }

    private async Task<SolicitudGarantia> ConstruirSolicitudAsync(RecepcionGarantiaDto dto, int idCliente, int? idEquipo, CancellationToken ct)
        => ConstruirSolicitud(dto, idCliente, idEquipo is int id ? Existente(await cambios.CargarEquipoAsync(id, ct)) : null);

    private SolicitudGarantia ConstruirSolicitud(RecepcionGarantiaDto dto, int idCliente, Equipo? equipo) => new()
    {
        IdCliente = idCliente,
        Codigo = $"SG-{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12))}",
        IdEquipo = equipo?.IdEquipo, Equipo = equipo,
        FallaReportada = dto.FallaReportada.Trim(), EstadoFisico = dto.EstadoFisico.Trim(),
        Accesorios = string.IsNullOrWhiteSpace(dto.Accesorios) ? null : dto.Accesorios.Trim(),
        IdUsuarioRecibe = Actor, FechaRecepcion = AhoraColombia()
    };

    private async Task<int?> ResolverEquipoAsync(GarantiaClienteDetalleDto detalle, int? idEquipo, CancellationToken ct)
    {
        if (detalle.ReferenciaSoporte is not null)
        {
            Exigir(idEquipo is null || idEquipo == detalle.IdEquipoSoporte, "El equipo debe ser el de la primera reclamación.");
            return detalle.IdEquipoSoporte;
        }
        // Venta directa: se atiende la unidad, sin equipo.
        if (detalle.TipoFacturado == "PRODUCTO" && detalle.IdOrdenServicioFacturada is null)
        {
            Exigir(idEquipo is null && detalle.Garantia.UnidadVerificada, "La atención directa requiere una unidad verificada sin equipo.");
            return null;
        }
        // Servicio, o producto instalado durante un servicio: se recibe el equipo completo.
        Exigir(detalle.TipoFacturado is "SERVICIO" or "PRODUCTO" && detalle.IdOrdenServicioFacturada.HasValue,
            "No se pudo verificar la orden del servicio.");
        return await EquipoDeOrdenAsync(detalle.IdOrdenServicioFacturada.GetValueOrDefault(), detalle.Garantia.IdCliente, idEquipo, ct);
    }

    private async Task<int?> EquipoDeOrdenAsync(int idOrden, int idCliente, int? idEquipo, CancellationToken ct)
    {
        var original = await cambios.ObtenerEquipoOriginalAsync(idOrden, ct);
        Exigir(original.HasValue && (idEquipo is null || original == idEquipo)
            && await cambios.EquipoCorrespondeAsync(original.GetValueOrDefault(), idCliente, ct),
            "El equipo debe corresponder a la orden original y a su cliente.");
        return original;
    }

    // ----- Asignación: Administrador o Gerente -----

    public Task AsignarTecnicoAsync(int id, AsignarTecnicoGarantiaDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, async solicitud =>
        {
            Exigir(solicitud.FechaEntrega is null && solicitud.Estado is EstadoSolicitudGarantiaEnum.RECIBIDA
                or EstadoSolicitudGarantiaEnum.EN_EVALUACION or EstadoSolicitudGarantiaEnum.EN_GESTION,
                "Esta solicitud ya no admite cambios de técnico.");
            Exigir(solicitud.IdTecnico != dto.IdTecnico, "Ese técnico ya es el responsable.");
            Exigir(solicitud.IdTecnico is null || !string.IsNullOrWhiteSpace(dto.Motivo), "Indica el motivo de la reasignación.");
            Exigir(await cambios.EsTecnicoActivoAsync(dto.IdTecnico, ct), "Selecciona un usuario activo con rol Técnico.");
            await AnotarAsignacionAsync(solicitud, dto, ct);
            solicitud.IdTecnico = dto.IdTecnico;
            solicitud.FechaAsignacion = AhoraColombia();
            if (solicitud.Estado != EstadoSolicitudGarantiaEnum.RECIBIDA)
                return;
            solicitud.Estado = EstadoSolicitudGarantiaEnum.EN_EVALUACION;
            await SituarEquipoAsync(solicitud, EstadosServicioSistema.Diagnostico, ct);
        }, ct);

    private async Task AnotarAsignacionAsync(SolicitudGarantia solicitud, AsignarTecnicoGarantiaDto dto, CancellationToken ct)
    {
        var nuevo = await cambios.NombreUsuarioAsync(dto.IdTecnico, ct);
        if (solicitud.IdTecnico is null)
        {
            Anotar(solicitud, "Asignación", $"Técnico responsable: {nuevo}.");
            return;
        }
        // El diagnóstico anterior se conserva con su autor hasta que el nuevo técnico registre el suyo.
        Anotar(solicitud, "Reasignación", $"De {await cambios.NombreUsuarioAsync(solicitud.IdTecnico, ct)} a {nuevo}. Motivo: {dto.Motivo?.Trim()}",
            antes: new { solicitud.IdTecnico, solicitud.FechaAsignacion, Diagnostico = DiagnosticoActual(solicitud) });
    }

    // ----- Diagnóstico y resultado: solo el técnico asignado -----

    public Task RegistrarDiagnosticoAsync(int id, RegistrarDiagnosticoGarantiaDto dto, CancellationToken ct = default)
        => CambiarComoTecnicoAsync(id, dto, (solicitud, tecnico) =>
        {
            Exigir(solicitud.Estado == EstadoSolicitudGarantiaEnum.EN_EVALUACION && solicitud.Decision == CoberturaGarantiaEnum.PENDIENTE,
                "El diagnóstico solo se registra antes de la decisión de cobertura.");
            var anterior = solicitud.FechaDiagnostico is null ? null : DiagnosticoActual(solicitud);
            solicitud.Causa = dto.Causa.Trim();
            solicitud.Hallazgos = dto.Hallazgos.Trim();
            solicitud.Recomendacion = dto.Recomendacion.Trim();
            solicitud.IdUsuarioDiagnostico = tecnico;
            solicitud.FechaDiagnostico = AhoraColombia();
            Anotar(solicitud, anterior is null ? "Diagnóstico" : "Actualización del diagnóstico",
                $"Causa: {solicitud.Causa}. Hallazgos: {solicitud.Hallazgos}. Recomendación: {solicitud.Recomendacion}.", tecnico, anterior);
            return Task.CompletedTask;
        }, ct);

    private static object DiagnosticoActual(SolicitudGarantia s)
        => new { s.Causa, s.Hallazgos, s.Recomendacion, s.IdUsuarioDiagnostico, s.FechaDiagnostico };

    public Task RegistrarResultadoAsync(int id, RegistrarResultadoGarantiaDto dto, CancellationToken ct = default)
        => CambiarComoTecnicoAsync(id, dto, async (solicitud, tecnico) =>
        {
            Exigir(solicitud.Estado == EstadoSolicitudGarantiaEnum.EN_GESTION, "El resultado se registra en una garantía aprobada y en gestión.");
            // Impide que el Taller reevalúe la orden entre esta comprobación y el guardado.
            if (solicitud.IdOrdenServicio is int idOrden)
                await AdquirirBloqueoAsync(RegistroTaller.Bloqueo(idOrden));
            Exigir((await cambios.ConsultarVinculosAsync(id, ct)).OrdenConResultado,
                "La orden vinculada todavía no tiene resultado técnico. Regístralo desde el Taller.");
            solicitud.Estado = EstadoSolicitudGarantiaEnum.LISTA_ENTREGA;
            await SituarEquipoAsync(solicitud, EstadosServicioSistema.Listo, ct);
            Anotar(solicitud, dto.Reparado == true ? "Resultado: reparado" : "Resultado: sin reparación", dto.Detalle.Trim(), tecnico);
        }, ct);

    // ----- Decisión y gestión: Administrador o Gerente -----

    public Task DecidirCoberturaAsync(int id, DecidirCoberturaGarantiaDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, async solicitud =>
        {
            Exigir(solicitud.Decision == CoberturaGarantiaEnum.PENDIENTE, "La cobertura ya fue decidida.");
            var aprobar = dto.Aprobar == true;
            Exigir(!aprobar || solicitud.IdGarantiaCliente.HasValue,
                "No tiene una garantía registrada. Para aprobarla hay que reconocerla primero.");
            var fueraDePlazo = await VigenciaVencidaAlRecibirAsync(solicitud, ct);
            Exigir(!aprobar || fueraDePlazo is null, $"La cobertura no se puede aprobar. Vigencia al recibir: {fueraDePlazo}.");
            // Fuera de plazo se puede rechazar sin evaluación técnica. En los demás casos decide sobre el diagnóstico.
            Exigir(solicitud.FechaDiagnostico.HasValue || fueraDePlazo is not null, "Falta el diagnóstico del técnico responsable.");
            solicitud.Decision = aprobar ? CoberturaGarantiaEnum.APROBADA : CoberturaGarantiaEnum.RECHAZADA;
            solicitud.MotivoDecision = dto.Motivo.Trim();
            solicitud.IdUsuarioDecision = Actor;
            solicitud.FechaDecision = AhoraColombia();
            solicitud.Estado = aprobar ? EstadoSolicitudGarantiaEnum.EN_GESTION : EstadoSolicitudGarantiaEnum.LISTA_ENTREGA;
            await SituarEquipoAsync(solicitud, aprobar ? EstadosServicioSistema.EnReparacion : EstadosServicioSistema.Listo, ct);
            Anotar(solicitud, aprobar ? "Garantía aprobada" : "Garantía rechazada", solicitud.MotivoDecision);
        }, ct);

    // Devuelve la vigencia encontrada si la unidad se recibió fuera de cobertura.
    private async Task<string?> VigenciaVencidaAlRecibirAsync(SolicitudGarantia solicitud, CancellationToken ct)
    {
        if (solicitud.IdGarantiaCliente is not int idGarantia) return null;
        var garantia = Existente(await consultas.ObtenerClienteAsync(idGarantia, ct)).Garantia;
        var suspensiones = await consultas.ConsultarSuspensionesAsync(idGarantia, ct);
        var recibida = solicitud.FechaRecepcion;
        var vigencia = ConsultaGarantiasService.VigenciaCliente(garantia, suspensiones, recibida);
        return vigencia.Vence is DateTime vence && recibida >= garantia.FechaInicio && recibida <= vence ? null : vigencia.Estado;
    }

    public Task VincularOrdenAsync(int id, VincularOrdenGarantiaDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, async solicitud =>
        {
            Exigir(solicitud.Estado == EstadoSolicitudGarantiaEnum.EN_GESTION && solicitud.IdEquipo.HasValue && solicitud.IdOrdenServicio is null,
                "Solo una garantía aprobada, con equipo y sin orden puede vincular una.");
            var orden = await cambios.BuscarOrdenAsync(dto.CodigoOrden.Trim(), ct);
            if (orden is not null)
            {
                // Con el bloqueo tomado se vuelve a leer: el Taller pudo liberarla o cambiarla.
                await AdquirirBloqueoAsync(RegistroTaller.Bloqueo(orden.IdOrdenServicio));
                orden = await cambios.BuscarOrdenAsync(orden.Codigo, ct);
            }
            Exigir(orden is { IdGarantiaCliente: null, FechaCierreAdministrativo: null } && orden.IdEquipo == solicitud.IdEquipo
                && orden.IdEstadoServicio != EstadosServicioSistema.Cancelado && orden.FechaIngreso.Date >= solicitud.FechaRecepcion.Date,
                "La orden debe ser del mismo equipo, estar activa y haberse abierto después de recibir la garantía.");
            // La orden tiene su propio responsable en el Taller, que puede ser otro técnico.
            Exigir(!await cambios.OrdenVinculadaAsync(orden!.IdOrdenServicio, ct), "La orden ya atiende otra garantía.");
            // La garantía deja la orden sin cobro: no puede borrar una deuda ni dinero ya recibido.
            Exigir(!await cambios.OrdenConCobrosAsync(orden.IdOrdenServicio, ct),
                "La orden ya tiene factura, pagos o crédito. La garantía se atiende en otra orden.");
            solicitud.IdOrdenServicio = orden.IdOrdenServicio;
            Anotar(solicitud, "Orden vinculada", $"La intervención se hace en la orden {orden.Codigo}.");
        }, ct);

    public Task RegistrarSuspensionAsync(int id, RegistrarSuspensionGarantiaDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, solicitud =>
        {
            var inicio = solicitud.FechaInicioSuspension ?? FechaEfectiva(dto.FechaInicio);
            DateTime? fin = dto.FechaFin is null ? null : FechaEfectiva(dto.FechaFin);
            Exigir(solicitud.Decision == CoberturaGarantiaEnum.APROBADA && solicitud.FechaEntrega is null
                && solicitud.FechaFinSuspension is null && inicio >= AlMinuto(solicitud.FechaRecepcion)
                && (fin is null || fin >= inicio), "La solicitud no admite el intervalo indicado.");
            Exigir(solicitud.FechaInicioSuspension is null || fin.HasValue, "El intervalo ya está abierto.");
            solicitud.FechaInicioSuspension = inicio;
            solicitud.FechaFinSuspension = fin;
            Anotar(solicitud, "Suspensión del plazo", $"Desde {inicio:dd/MM/yyyy HH:mm}" + (fin is null ? "." : $" hasta {fin:dd/MM/yyyy HH:mm}."));
            return Task.CompletedTask;
        }, ct);

    public Task RegistrarCostosAsync(int id, RegistrarCostosAtencionDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, solicitud =>
        {
            var antes = new { solicitud.CostoManoObraInterna, solicitud.CostoServicioExterno, solicitud.OtrosCostos };
            solicitud.CostoManoObraInterna = Importe(dto.CostoManoObraInterna);
            solicitud.CostoServicioExterno = Importe(dto.CostoServicioExterno);
            solicitud.OtrosCostos = Importe(dto.OtrosCostosGarantia);
            Anotar(solicitud, ConsultaGarantiasService.EventoCostos, $"Mano de obra: {Cifra(solicitud.CostoManoObraInterna)}. " +
                $"Servicio externo: {Cifra(solicitud.CostoServicioExterno)}. Otros: {Cifra(solicitud.OtrosCostos)}.", antes: antes);
            return Task.CompletedTask;
        }, ct);

    private static string Cifra(decimal? valor) => valor?.Cifra() ?? "sin dato";

    // ----- Entrega y cierre: Administrador o Gerente -----

    public Task RegistrarEntregaAsync(int id, RegistrarEntregaGarantiaDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, async solicitud =>
        {
            var fecha = FechaEfectiva(dto.FechaEntrega);
            var vinculos = await cambios.ConsultarVinculosAsync(id, ct);
            Exigir(solicitud.Estado == EstadoSolicitudGarantiaEnum.LISTA_ENTREGA, "La garantía todavía no está lista para entregar.");
            Exigir(vinculos.OrdenEntregada, "Registra primero la entrega de la orden vinculada.");
            Exigir(!vinculos.ReclamoProveedorAbierto, "La unidad tiene un reclamo con el proveedor sin terminar. Registra su destino, o anúlalo si no se envió.");
            Exigir(vinculos.UltimoDestino != DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR,
                "El proveedor se quedó con la unidad. Entrega el reemplazo.");
            await EntregarAsync(solicitud, fecha, dto.Constancia, vinculos, ct);
        }, ct);

    public Task CerrarSolicitudAsync(int id, CerrarSolicitudGarantiaDto dto, CancellationToken ct = default)
        => CambiarSolicitudAsync(id, dto, async solicitud =>
        {
            Exigir(solicitud.FechaEntrega.HasValue && solicitud.FechaCierre is null, "Solo se cierra una garantía entregada y sin cerrar.");
            Exigir((await cambios.ConsultarVinculosAsync(id, ct)).SinPendientesDeOrden,
                "La orden vinculada tiene obligaciones pendientes. Resuélvelas y ciérrala primero.");
            Cerrar(solicitud);
        }, ct);

    private async Task EntregarAsync(
        SolicitudGarantia solicitud, DateTime fecha, string constancia, VinculosSolicitudDto vinculos, CancellationToken ct)
    {
        Exigir(solicitud.FechaEntrega is null && fecha >= AlMinuto(solicitud.FechaDecision ?? solicitud.FechaRecepcion)
            && (solicitud.FechaInicioSuspension is null || fecha >= solicitud.FechaInicioSuspension)
            && (solicitud.FechaFinSuspension is null || fecha >= solicitud.FechaFinSuspension),
            "La fecha de entrega no puede ser anterior a la decisión ni a la suspensión.");
        solicitud.FechaEntrega = fecha;
        if (solicitud.FechaInicioSuspension.HasValue)
            solicitud.FechaFinSuspension ??= fecha;
        await SituarEquipoAsync(solicitud, EstadosServicioSistema.Entregado, ct);
        Anotar(solicitud, "Entrega", $"Entregada el {fecha:dd/MM/yyyy HH:mm}. {constancia.Trim()}");
        if (vinculos.SinPendientesDeOrden)
            Cerrar(solicitud);
    }

    private void Cerrar(SolicitudGarantia solicitud)
    {
        solicitud.Estado = EstadoSolicitudGarantiaEnum.CERRADA;
        solicitud.FechaCierre = AhoraColombia();
        Anotar(solicitud, "Cierre", "Sin obligaciones pendientes.");
    }

    // ----- Reemplazo de la unidad -----

    public async Task<int> RegistrarReemplazoAsync(int id, RegistrarReemplazoGarantiaDto dto, CancellationToken ct = default)
    {
        _ = Actor;
        Validar(dto);
        var clave = ClaveOperacion($"reemplazo:{id}", dto.Operacion);
        var fecha = FechaEfectiva(dto.FechaEntrega);
        var huella = HuellaSolicitud(new { dto.IdLoteProductoReemplazo, fecha, dto.RecibeOriginal, Constancia = dto.Constancia.Trim() });
        // También la unidad original: su destino depende de si ya hubo reemplazo.
        var original = await UnidadCubiertaAsync(id, ct);
        return await EjecutarAsync([$"garantias:solicitud:{id}", $"garantias:lote:{original}",
            $"garantias:lote:{dto.IdLoteProductoReemplazo}"], async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct) is int existente)
                return existente;
            var solicitud = await CargarSolicitudVersionadaAsync(id, dto.Version, ct);
            Exigir(solicitud.Decision == CoberturaGarantiaEnum.APROBADA && solicitud.FechaEntrega is null, "La solicitud no autoriza el reemplazo.");
            var anterior = Existente(await cambios.CargarClienteAsync(solicitud.IdGarantiaCliente.GetValueOrDefault(), ct));
            var vinculos = await cambios.ConsultarVinculosAsync(id, ct);
            Exigir(vinculos.OrdenEntregada, "Registra primero la entrega de la orden vinculada.");
            Exigir(vinculos.UltimoDestino != DestinoFisicoGarantiaProveedorEnum.DEVOLUCION_CLIENTE,
                "La unidad ya volvió al cliente desde el proveedor. No se puede entregar además un reemplazo.");
            await ValidarReemplazoAsync(anterior, original, dto.IdLoteProductoReemplazo, ct);
            await MoverAsync(OperacionInventario.EntregarReemplazo, [new(dto.IdLoteProductoReemplazo)],
                new(dto.Operacion, Actor, $"Reemplazo de la garantía {solicitud.Codigo}", solicitud.IdOrdenServicio), ct);
            if (dto.RecibeOriginal == true)
                await RecibirPropiedadAsync(solicitud, original, dto.Constancia, ct);
            return await RenovarAsync(solicitud, anterior, dto, clave, huella, fecha, vinculos, ct);
        }, ct);
    }

    private async Task<int> UnidadCubiertaAsync(int idSolicitud, CancellationToken ct)
    {
        var solicitud = Existente(await EjecutarConManejoPersistenciaAsync(() => consultas.ObtenerSolicitudAsync(idSolicitud, ct)));
        Exigir(solicitud.IdLoteProducto.HasValue, "Debe verificarse la unidad cubierta antes del reemplazo.");
        return solicitud.IdLoteProducto.GetValueOrDefault();
    }

    public async Task RecibirUnidadReemplazadaAsync(int id, RecibirUnidadReemplazadaDto dto, CancellationToken ct = default)
    {
        _ = Actor;
        Validar(dto);
        var clave = ClaveOperacion($"recibe-unidad:{id}", dto.Operacion);
        var constancia = dto.Constancia.Trim();
        var huella = HuellaSolicitud(new { constancia });
        var original = await UnidadCubiertaAsync(id, ct);
        await EjecutarAsync([$"garantias:solicitud:{id}", $"garantias:lote:{original}"], async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct) is not null)
                return true;
            var solicitud = await CargarSolicitudVersionadaAsync(id, dto.Version, ct);
            Exigir(await consultas.SustitucionDeSolicitudAsync(id, ct) is { Recibida: false } cambio && cambio.IdUnidadOriginal == original,
                "Solo se recibe, y una sola vez, la unidad de un cliente que ya tiene su reemplazo.");
            await RecibirPropiedadAsync(solicitud, original, constancia, ct);
            Auditar(nameof(LoteProducto), original, clave, new { HuellaSolicitud = huella, constancia });
            return true;
        }, ct);
    }

    // Formaliza el cambio de dueño. No suma existencias: alguien la revisa antes de poder venderla.
    private async Task RecibirPropiedadAsync(SolicitudGarantia solicitud, int idUnidad, string constancia, CancellationToken ct)
    {
        var unidad = Existente(await inventario.ObtenerLoteAsync(idUnidad, ct));
        await EnInventarioAsync(() => escritor.RecibirPropiedadAsync(idUnidad, new(Guid.NewGuid(), Actor,
            SustitucionGarantiaDto.MotivoRecepcion + solicitud.Codigo), ct));
        Anotar(solicitud, "Cambio de propiedad", $"La unidad {unidad.Serial} pasa a ser del negocio. {constancia.Trim()}");
    }

    private async Task ValidarReemplazoAsync(GarantiaCliente anterior, int idCubierta, int idReemplazo, CancellationToken ct)
    {
        Exigir(anterior.Estado is not (EstadoGarantiaEnum.SUSTITUIDA or EstadoGarantiaEnum.ANULADA)
            && anterior.GarantiaDias > 0 && await consultas.ObtenerRenovacionAsync(anterior.IdGarantiaCliente, ct) is null,
            "La cobertura original no admite otra renovación.");
        var origen = Existente(await consultas.ObtenerClienteAsync(anterior.IdGarantiaCliente, ct));
        Exigir(origen.TipoFacturado == "PRODUCTO" && origen.Garantia.UnidadVerificada && origen.Garantia.IdLoteProducto == idCubierta,
            "Debe verificarse la unidad cubierta antes del reemplazo.");
        var original = Existente(await inventario.ObtenerLoteAsync(idCubierta, ct));
        var reemplazo = Existente(await inventario.ObtenerLoteAsync(idReemplazo, ct));
        Exigir(reemplazo.IdLoteProducto != original.IdLoteProducto && reemplazo.EsIndividualizado
            && reemplazo.IdProducto == original.IdProducto && reemplazo.Estado == EstadoLoteProductoEnum.DISPONIBLE
            && reemplazo.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && reemplazo.CantidadDisponible == 1,
            "El reemplazo debe ser otra unidad propia y disponible del mismo producto.");
        Exigir(!await consultas.TieneReclamoAbiertoAsync(idReemplazo, ct), "Esa unidad tiene un reclamo pendiente con el proveedor. Elige otra.");
    }

    private async Task<int> RenovarAsync(SolicitudGarantia solicitud, GarantiaCliente anterior, RegistrarReemplazoGarantiaDto dto,
        string clave, string huella, DateTime fecha, VinculosSolicitudDto vinculos, CancellationToken ct)
    {
        var nueva = new GarantiaCliente
        {
            IdFacturaDetalle = anterior.IdFacturaDetalle, IdOrdenServicioOrigen = anterior.IdOrdenServicioOrigen,
            IdGarantiaClienteAnterior = anterior.IdGarantiaCliente, Condicion = anterior.Condicion,
            IdSolicitudOrigen = solicitud.IdSolicitudGarantia, IdLoteProducto = dto.IdLoteProductoReemplazo,
            FechaInicio = fecha, GarantiaDias = anterior.GarantiaDias, Estado = EstadoGarantiaEnum.ACTIVA
        };
        anterior.Estado = EstadoGarantiaEnum.SUSTITUIDA;
        Anotar(solicitud, "Sustitución", $"Se entrega la unidad {dto.IdLoteProductoReemplazo} y se renueva la cobertura.");
        solicitud.Estado = EstadoSolicitudGarantiaEnum.LISTA_ENTREGA;
        await EntregarAsync(solicitud, fecha, dto.Constancia, vinculos, ct);
        cambios.Agregar(nueva);
        Auditar(nameof(GarantiaCliente), anterior.IdGarantiaCliente, "Sustitución", new { dto.IdLoteProductoReemplazo, dto.Operacion, fecha });
        return await GuardarAltaAsync(() => nueva.IdGarantiaCliente, nameof(GarantiaCliente), clave,
            new { HuellaSolicitud = huella, nueva.IdGarantiaClienteAnterior, nueva.IdSolicitudOrigen, nueva.IdLoteProducto, nueva.FechaInicio }, ct);
    }

    // ----- Apoyo -----

    private Task CambiarSolicitudAsync(
        int id, CambioVersionadoGarantiaDto dto, Func<SolicitudGarantia, Task> aplicar, CancellationToken ct)
    {
        _ = Actor;
        Validar(dto);
        return EjecutarAsync([$"garantias:solicitud:{id}"], async () =>
        {
            await aplicar(await CargarSolicitudVersionadaAsync(id, dto.Version, ct));
            return true;
        }, ct);
    }

    private Task CambiarComoTecnicoAsync(
        int id, CambioVersionadoGarantiaDto dto, Func<SolicitudGarantia, string, Task> aplicar, CancellationToken ct)
    {
        var tecnico = contexto.IdTecnico ?? throw new UnauthorizedAccessException();
        Validar(dto);
        return EjecutarTransaccionAsync([$"garantias:solicitud:{id}"], async () =>
        {
            var solicitud = await CargarSolicitudVersionadaAsync(id, dto.Version, ct);
            Exigir(solicitud.IdTecnico == tecnico && await cambios.EsTecnicoActivoAsync(tecnico, ct),
                "Solo el técnico responsable puede registrar el diagnóstico y el resultado.");
            await aplicar(solicitud, tecnico);
            return true;
        }, ct);
    }

    private async Task<SolicitudGarantia> CargarSolicitudVersionadaAsync(int id, byte[]? version, CancellationToken ct)
    {
        var solicitud = Existente(await cambios.CargarSolicitudAsync(id, ct));
        ComprobarVersion(solicitud.Version, version);
        return solicitud;
    }

    // Una orden en curso u otra reclamación del mismo equipo tienen prioridad sobre su situación.
    private async Task SituarEquipoAsync(SolicitudGarantia solicitud, int idEstado, CancellationToken ct)
    {
        if (solicitud.Equipo is { } equipo
            && await cambios.EquipoSinOtraAtencionAsync(equipo.IdEquipo, solicitud.IdSolicitudGarantia, ct))
            equipo.IdEstadoServicio = idEstado;
    }

    private void Anotar(SolicitudGarantia solicitud, string evento, string? detalle, string? actor = null, object? antes = null)
        => cambios.Agregar(new Auditoria
        {
            Tabla = TablaSolicitudes, RegistroId = solicitud.IdSolicitudGarantia, IdUsuario = actor ?? Actor, Modulo = "Garantias",
            Observacion = evento, Accion = AccionAuditoriaEnum.UPDATE, CreatedAt = AhoraColombia(),
            ValoresAnteriores = antes is null ? null : JsonSerializer.Serialize(antes),
            ValoresNuevos = JsonSerializer.Serialize(new { Evento = evento, Detalle = detalle, Estado = solicitud.Estado.ToString() })
        });

    // Los formularios envían la hora sin segundos.
    private static DateTime AlMinuto(DateTime fecha) => fecha.AddTicks(-(fecha.Ticks % TimeSpan.TicksPerMinute));
}
