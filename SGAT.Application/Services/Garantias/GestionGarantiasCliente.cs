using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

public sealed partial class GestionGarantiasService
{
    public Task<int> RegistrarAtencionAsync(RegistrarAtencionGarantiaDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var clave = ClaveOperacion("atencion", dto.Operacion);
        var claveAnterior = ClaveOperacion($"atencion:{dto.IdGarantiaCliente}", dto.Operacion);
        var huella = HuellaSolicitud(new { dto.IdGarantiaCliente, dto.IdEquipo, dto.Observaciones });
        return EjecutarAsync([$"garantias:cliente:{dto.IdGarantiaCliente}", $"garantias:operacion:{clave}"], async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct, claveAnterior) is int existente)
                return existente;
            var detalle = Existente(await consultas.ObtenerClienteAsync(dto.IdGarantiaCliente, ct));
            Exigir(detalle.Garantia.Estado is not (EstadoGarantiaEnum.ANULADA or EstadoGarantiaEnum.SUSTITUIDA),
                "La cobertura está anulada o sustituida. Consulte la garantía vigente.");
            Exigir(!await cambios.TieneAtencionAbiertaAsync(dto.IdGarantiaCliente, ct),
                "La cobertura ya tiene una reclamación abierta.");
            var idEquipo = await ResolverEquipoAsync(detalle, dto.IdEquipo, ct);
            var equipo = idEquipo is int id ? Existente(await cambios.CargarEquipoAsync(id, ct)) : null;
            var orden = new OrdenServicio
            {
                IdGarantiaCliente = dto.IdGarantiaCliente, IdEquipo = idEquipo, Equipo = equipo, IdUsuarioCrea = Actor,
                Codigo = $"GAR-{Guid.NewGuid():N}", CoberturaGarantia = CoberturaGarantiaEnum.PENDIENTE,
                TipoAtencion = detalle.TipoFacturado == "SERVICIO" ? TipoAtencionOrdenServicioEnum.GARANTIA_SERVICIO
                    : TipoAtencionOrdenServicioEnum.GARANTIA_PRODUCTO,
                FechaIngreso = AhoraColombia(), Observaciones = dto.Observaciones
            };
            // Con otra orden activa la reclamación se registra, pero no cambia la situación del equipo.
            EstadoAtencion.AplicarProgreso(orden, EstadoOrden.PendienteRevision, await cambios.EsAtencionVigenteAsync(orden, ct));
            RegistrarHistorial(orden, "Atención de garantía registrada.");
            cambios.Agregar(orden);
            return await GuardarAltaAsync(() => orden.IdOrdenServicio, nameof(OrdenServicio), clave,
                new { HuellaSolicitud = huella, orden.IdGarantiaCliente, orden.IdEquipo, orden.TipoAtencion,
                    orden.CoberturaGarantia, orden.Observaciones }, ct);
        }, ct);
    }

    private async Task<int?> ResolverEquipoAsync(GarantiaClienteDetalleDto detalle, int? idEquipo, CancellationToken ct)
    {
        // Venta directa: se atiende la unidad, sin equipo.
        if (detalle.TipoFacturado == "PRODUCTO" && detalle.IdOrdenServicioFacturada is null)
        {
            Exigir(idEquipo is null && detalle.Garantia.UnidadVerificada, "La atención directa requiere una unidad verificada sin equipo.");
            return null;
        }
        // Servicio, o producto instalado durante un servicio: se recibe el equipo completo.
        Exigir(detalle.TipoFacturado is "SERVICIO" or "PRODUCTO" && detalle.IdOrdenServicioFacturada.HasValue,
            "No se pudo verificar la orden del servicio facturado.");
        var original = await cambios.ObtenerEquipoOriginalAsync(detalle.IdOrdenServicioFacturada.GetValueOrDefault(), ct);
        Exigir(original.HasValue && (idEquipo is null || original == idEquipo)
            && await cambios.EquipoCorrespondeAsync(original.GetValueOrDefault(), detalle.Garantia.IdCliente, ct),
            "El equipo debe corresponder a la orden original y al cliente de la factura.");
        return original;
    }

    public async Task DecidirCoberturaAsync(int id, DecidirCoberturaGarantiaDto dto, CancellationToken ct = default)
    {
        _ = Actor;
        Validar(dto);
        var atencion = await ObtenerAtencionParaCambioAsync(id, ct);
        await EjecutarAsync(RecursosAtencion(id, atencion.IdGarantiaCliente), async () =>
        {
            var orden = await CargarAtencionVersionadaAsync(id, atencion.IdGarantiaCliente, dto.Version, ct);
            Exigir(orden.CoberturaGarantia == CoberturaGarantiaEnum.PENDIENTE && orden.FechaEntrega is null,
                "Solo se puede decidir una cobertura pendiente.");
            if (dto.Aprobar == true)
                await ValidarVigenciaAlIngresoAsync(atencion.IdGarantiaCliente, orden.FechaIngreso, ct);
            RegistrarDecisionCobertura(orden, dto);
            return true;
        }, ct);
    }

    private async Task ValidarVigenciaAlIngresoAsync(int idGarantia, DateTime ingreso, CancellationToken ct)
    {
        var garantia = Existente(await consultas.ObtenerClienteAsync(idGarantia, ct)).Garantia;
        var suspensiones = await consultas.ConsultarSuspensionesAsync(idGarantia, ct);
        var vigencia = ConsultaGarantiasService.VigenciaCliente(garantia, suspensiones, ingreso);
        Exigir(vigencia.Vence is DateTime vence && ingreso >= garantia.FechaInicio && ingreso <= vence,
            $"La cobertura no se puede aprobar. Vigencia al ingreso: {vigencia.Estado}.");
    }

    private void RegistrarDecisionCobertura(OrdenServicio orden, DecidirCoberturaGarantiaDto dto)
    {
        var anterior = orden.CoberturaGarantia;
        orden.CoberturaGarantia = dto.Aprobar == true ? CoberturaGarantiaEnum.APROBADA : CoberturaGarantiaEnum.RECHAZADA;
        orden.MotivoDecisionCobertura = dto.Motivo.Trim();
        orden.IdUsuarioDecisionCobertura = Actor;
        orden.FechaDecisionCobertura = DateTime.UtcNow;
        Auditar(nameof(OrdenServicio), orden.IdOrdenServicio, "Decisión de cobertura",
            new { anterior, orden.CoberturaGarantia, orden.MotivoDecisionCobertura, orden.FechaDecisionCobertura });
    }

    public Task RegistrarSuspensionAsync(int id, RegistrarSuspensionGarantiaDto dto, CancellationToken ct = default)
        => CambiarAtencionAsync(id, dto, "Suspensión", orden =>
        {
            var inicio = orden.FechaInicioSuspension ?? FechaEfectiva(dto.FechaInicio);
            DateTime? fin = dto.FechaFin is null ? null : FechaEfectiva(dto.FechaFin);
            Exigir(orden.CoberturaGarantia == CoberturaGarantiaEnum.APROBADA && orden.FechaEntrega is null
                && orden.FechaFinSuspension is null && inicio >= orden.FechaIngreso
                && (fin is null || fin >= inicio), "La atención no admite el intervalo indicado.");
            Exigir(orden.FechaInicioSuspension is null || fin.HasValue, "El intervalo ya está abierto.");
            orden.FechaInicioSuspension = inicio;
            orden.FechaFinSuspension = fin;
            return new { inicio, fin };
        }, ct);

    public Task RegistrarEntregaAsync(int id, RegistrarEntregaGarantiaDto dto, CancellationToken ct = default)
        => CambiarAtencionAsync(id, dto, "Entrega efectiva", async orden =>
        {
            var fecha = FechaEfectiva(dto.FechaEntrega);
            ValidarEntrega(orden, fecha);
            await AplicarEntregaAsync(orden, fecha, ct);
            return (object)new { orden.FechaEntrega, orden.FechaFinSuspension };
        }, ct);

    private static void ValidarEntrega(OrdenServicio orden, DateTime fecha)
    {
        Exigir(orden.CoberturaGarantia is CoberturaGarantiaEnum.APROBADA or CoberturaGarantiaEnum.RECHAZADA
            && orden.EstadoOrden is EstadoOrden.Finalizado or EstadoOrden.NoReparable && orden.FechaEntrega is null
            && fecha >= orden.FechaIngreso && (orden.FechaInicioSuspension is null || fecha >= orden.FechaInicioSuspension)
            && (orden.FechaFinSuspension is null || fecha >= orden.FechaFinSuspension),
            "La entrega requiere una atención concluida y fechas consistentes.");
        Exigir(orden.FechaCierre is DateTime cierre
            && TimeZoneInfo.ConvertTimeToUtc(fecha, ZonaColombia) >= DateTime.SpecifyKind(cierre, DateTimeKind.Utc),
            "La entrega requiere un cierre técnico registrado y no puede ser anterior a ese cierre.");
    }

    private async Task AplicarEntregaAsync(OrdenServicio orden, DateTime fecha, CancellationToken ct)
    {
        orden.FechaEntrega = fecha;
        if (orden.FechaInicioSuspension.HasValue)
            orden.FechaFinSuspension ??= fecha;
        EstadoAtencion.AplicarCustodia(orden, EstadosServicioSistema.Entregado, await cambios.EsAtencionVigenteAsync(orden, ct));
        RegistrarHistorial(orden, "Entrega efectiva de la garantía.");
    }

    private void RegistrarHistorial(OrdenServicio orden, string comentario)
        => orden.HistorialesServicio.Add(new HistorialServicio
        {
            IdEstadoServicio = orden.IdEstadoServicio, IdUsuario = Actor,
            Comentario = comentario, CreatedAt = AhoraColombia()
        });

    public async Task<int> RegistrarReemplazoAsync(int id, RegistrarReemplazoGarantiaDto dto, CancellationToken ct = default)
    {
        _ = Actor;
        Validar(dto);
        var clave = ClaveOperacion($"reemplazo:{id}", dto.Operacion);
        var fecha = FechaEfectiva(dto.FechaEntrega);
        var huella = HuellaSolicitud(new { dto.IdLoteProductoReemplazo, fecha });
        var detalle = await ObtenerAtencionParaCambioAsync(id, ct);
        var recursos = RecursosAtencion(id, detalle.IdGarantiaCliente)
            .Append($"garantias:lote:{dto.IdLoteProductoReemplazo}");
        return await EjecutarAsync(recursos, async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct) is int existente)
                return existente;
            var escritor = Escritor();
            var orden = await CargarAtencionVersionadaAsync(id, detalle.IdGarantiaCliente, dto.Version, ct);
            var anterior = Existente(await cambios.CargarClienteAsync(detalle.IdGarantiaCliente, ct));
            Exigir(orden.CoberturaGarantia == CoberturaGarantiaEnum.APROBADA
                && orden.TipoAtencion == TipoAtencionOrdenServicioEnum.GARANTIA_PRODUCTO, "La orden no autoriza el reemplazo.");
            ValidarEntrega(orden, fecha);
            await ValidarReemplazoAsync(anterior, dto.IdLoteProductoReemplazo, ct);
            return await RenovarAsync(escritor, orden, anterior, dto, clave, huella, fecha, ct);
        }, ct);
    }

    private async Task ValidarReemplazoAsync(GarantiaCliente anterior, int idReemplazo, CancellationToken ct)
    {
        Exigir(anterior.Estado is not (EstadoGarantiaEnum.SUSTITUIDA or EstadoGarantiaEnum.ANULADA)
            && anterior.GarantiaDias > 0 && await consultas.ObtenerRenovacionAsync(anterior.IdGarantiaCliente, ct) is null,
            "La cobertura original no admite otra renovación.");
        var origen = Existente(await consultas.ObtenerClienteAsync(anterior.IdGarantiaCliente, ct));
        Exigir(origen.Garantia.UnidadVerificada && origen.Garantia.IdLoteProducto.HasValue,
            "Debe verificarse la unidad cubierta antes del reemplazo.");
        var original = Existente(await inventario.ObtenerLoteAsync(origen.Garantia.IdLoteProducto.GetValueOrDefault(), ct));
        var reemplazo = Existente(await inventario.ObtenerLoteAsync(idReemplazo, ct));
        Exigir(reemplazo.IdLoteProducto != original.IdLoteProducto && reemplazo.EsIndividualizado
            && reemplazo.IdProducto == original.IdProducto && reemplazo.Estado == EstadoLoteProductoEnum.DISPONIBLE
            && reemplazo.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && reemplazo.CantidadDisponible == 1,
            "El reemplazo debe ser otra unidad propia y disponible del mismo producto.");
    }

    private async Task<int> RenovarAsync(IEscritorInventarioGarantias escritor, OrdenServicio orden,
        GarantiaCliente anterior, RegistrarReemplazoGarantiaDto dto, string clave, string huella,
        DateTime fecha, CancellationToken ct)
    {
        var reemplazo = dto.IdLoteProductoReemplazo;
        var operacion = dto.Operacion;
        await escritor.AplicarAsync(new(reemplazo, AccionInventarioGarantia.EntregarReemplazo, operacion, 1,
            Actor, "Reemplazo total", IdOrden: orden.IdOrdenServicio), ct);
        var nueva = new GarantiaCliente
        {
            IdFacturaDetalle = anterior.IdFacturaDetalle, IdGarantiaClienteAnterior = anterior.IdGarantiaCliente,
            IdOrdenServicioOrigen = orden.IdOrdenServicio, IdLoteProducto = reemplazo,
            FechaInicio = fecha, GarantiaDias = anterior.GarantiaDias, Estado = EstadoGarantiaEnum.ACTIVA
        };
        anterior.Estado = EstadoGarantiaEnum.SUSTITUIDA;
        await AplicarEntregaAsync(orden, fecha, ct);
        cambios.Agregar(nueva);
        Auditar(nameof(GarantiaCliente), anterior.IdGarantiaCliente, "Sustitución", new { reemplazo, operacion, fecha });
        return await GuardarAltaAsync(() => nueva.IdGarantiaCliente, nameof(GarantiaCliente), clave,
            new { HuellaSolicitud = huella, nueva.IdGarantiaClienteAnterior, nueva.IdOrdenServicioOrigen,
                nueva.IdLoteProducto, nueva.FechaInicio }, ct);
    }

    public Task RegistrarCostosAtencionAsync(int id, RegistrarCostosAtencionDto dto, CancellationToken ct = default)
        => CambiarAtencionAsync(id, dto, "Costos internos", orden =>
        {
            var anterior = new { orden.CostoManoObraInterna, orden.CostoServicioExterno, orden.OtrosCostosGarantia };
            orden.CostoManoObraInterna = Importe(dto.CostoManoObraInterna);
            orden.CostoServicioExterno = Importe(dto.CostoServicioExterno);
            orden.OtrosCostosGarantia = Importe(dto.OtrosCostosGarantia);
            return new { anterior, orden.CostoManoObraInterna, orden.CostoServicioExterno, orden.OtrosCostosGarantia };
        }, ct);

    public Task RegistrarDefectoAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.BloquearDefecto, ct);

    public Task IniciarRevisionAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.IniciarRevision, ct);

    public Task RecuperarUnidadAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.RecuperarUnidad, ct);

    public Task DarDeBajaAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.DarDeBaja, ct);

    private Task CambiarUnidadAsync(RegistrarProductoDefectuosoDto dto, AccionInventarioGarantia accion, CancellationToken ct)
    {
        Validar(dto);
        var clave = ClaveOperacion($"lote:{dto.IdLoteProducto}:{accion}", dto.Operacion);
        var motivo = dto.Motivo.Trim();
        var huella = HuellaSolicitud(new { motivo });
        return EjecutarAsync([$"garantias:lote:{dto.IdLoteProducto}"], async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct) is not null)
                return true;
            var escritor = Escritor();
            var lote = Existente(await cambios.CargarLoteAsync(dto.IdLoteProducto, ct));
            ComprobarVersion(lote.Version, dto.Version);
            ValidarUnidadLocal(lote, accion);
            await escritor.AplicarAsync(new(lote.IdLoteProducto, accion,
                dto.Operacion, 1, Actor, motivo), ct);
            Auditar(nameof(LoteProducto), lote.IdLoteProducto, clave, new { HuellaSolicitud = huella, motivo, dto.Operacion, accion });
            return true;
        }, ct);
    }

    private static void ValidarUnidadLocal(LoteProducto lote, AccionInventarioGarantia accion)
    {
        Exigir(lote.EsIndividualizado && lote.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
            && lote.Custodia == CustodiaLoteProductoEnum.LOCAL, "La operación requiere una unidad propia verificada en el local.");
        var permitido = accion switch
        {
            AccionInventarioGarantia.BloquearDefecto => lote.Estado is EstadoLoteProductoEnum.DISPONIBLE or EstadoLoteProductoEnum.RESERVADO,
            AccionInventarioGarantia.IniciarRevision => lote.Estado == EstadoLoteProductoEnum.DEFECTUOSO,
            AccionInventarioGarantia.RecuperarUnidad => lote.Estado == EstadoLoteProductoEnum.EN_REVISION,
            AccionInventarioGarantia.DarDeBaja => lote.Estado is EstadoLoteProductoEnum.DEFECTUOSO or EstadoLoteProductoEnum.EN_REVISION,
            _ => false
        };
        Exigir(permitido, "La unidad no está en un estado válido para esta operación.");
    }

    private Task CambiarAtencionAsync(int id, CambioVersionadoGarantiaDto dto, string operacion,
        Func<OrdenServicio, object> aplicar, CancellationToken ct)
        => CambiarAtencionAsync(id, dto, operacion, orden => Task.FromResult(aplicar(orden)), ct);

    private async Task CambiarAtencionAsync(int id, CambioVersionadoGarantiaDto dto, string operacion,
        Func<OrdenServicio, Task<object>> aplicar, CancellationToken ct)
    {
        _ = Actor;
        Validar(dto);
        var atencion = await ObtenerAtencionParaCambioAsync(id, ct);
        await EjecutarAsync(RecursosAtencion(id, atencion.IdGarantiaCliente), async () =>
        {
            var orden = await CargarAtencionVersionadaAsync(id, atencion.IdGarantiaCliente, dto.Version, ct);
            Auditar(nameof(OrdenServicio), id, operacion, await aplicar(orden));
            return true;
        }, ct);
    }

    private static string[] RecursosAtencion(int idOrden, int idGarantia)
        => [$"garantias:orden:{idOrden}", $"garantias:cliente:{idGarantia}"];

    private async Task<AtencionGarantiaDetalleDto> ObtenerAtencionParaCambioAsync(int id, CancellationToken ct)
        => Existente(await EjecutarConManejoPersistenciaAsync(() => consultas.ObtenerAtencionAsync(id, ct)));

    private async Task<OrdenServicio> CargarAtencionVersionadaAsync(
        int id, int idGarantia, byte[]? version, CancellationToken ct)
    {
        var orden = Existente(await cambios.CargarOrdenAsync(id, ct));
        Exigir(orden.IdGarantiaCliente == idGarantia, "La garantía asociada cambió. Vuelva a consultar la atención.");
        ComprobarVersion(orden.Version, version);
        return orden;
    }
}
