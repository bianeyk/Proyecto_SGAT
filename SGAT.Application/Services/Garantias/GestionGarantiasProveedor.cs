using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

public sealed partial class GestionGarantiasService
{
    public Task<int> RegistrarReclamoAsync(RegistrarReclamoProveedorDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var fecha = FechaEfectiva(dto.FechaDeteccion);
        var clave = ClaveOperacion("reclamo", dto.Operacion);
        var claveAnterior = ClaveOperacion($"reclamo:{dto.IdLoteProducto}", dto.Operacion);
        var huella = HuellaSolicitud(dto with { FechaDeteccion = fecha, MotivoReclamo = dto.MotivoReclamo.Trim() });
        // La solicitud también, para que no se entregue mientras se reclama su unidad.
        string[] recursos = [$"garantias:lote:{dto.IdLoteProducto}", $"garantias:operacion:{clave}",
            .. dto.IdSolicitudGarantia is int solicitud ? [$"garantias:solicitud:{solicitud}"] : Array.Empty<string>()];
        return EjecutarAsync(recursos, async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct, claveAnterior) is int anterior)
                return anterior;
            var lote = Existente(await inventario.ObtenerLoteAsync(dto.IdLoteProducto, ct));
            var proveedor = await ValidarReclamoAsync(dto, lote, fecha, ct);
            var reclamo = CrearReclamo(dto, proveedor, fecha);
            // La unidad que se recibió de un cliente conserva el vínculo con su garantía, aunque ya esté cerrada.
            if (dto.Origen == OrigenGarantiaProveedorEnum.BODEGA
                && await consultas.SustitucionDeUnidadAsync(dto.IdLoteProducto, ct) is { } cambio)
                (reclamo.IdGarantiaCliente, reclamo.IdSolicitudGarantia) = (cambio.IdGarantiaOriginal, cambio.IdSolicitud);
            cambios.Agregar(reclamo);
            return await GuardarAltaAsync(() => reclamo.IdGarantiaProveedor, nameof(GarantiaProveedor), clave,
                new { HuellaSolicitud = huella, reclamo.IdLoteProducto, reclamo.IdProveedor, reclamo.Origen,
                    reclamo.MotivoReclamo, fecha }, ct);
        }, ct);
    }

    private async Task<int> ValidarReclamoAsync(
        RegistrarReclamoProveedorDto dto, LoteGarantiasDto lote, DateTime fecha, CancellationToken ct)
    {
        Exigir(lote.EsIndividualizado && lote.CantidadInicial == 1 && !string.IsNullOrWhiteSpace(lote.Serial)
            && lote.IdProveedor.HasValue, "Se requiere una unidad verificada y una compra con proveedor.");
        Exigir(fecha.Date >= lote.FechaIngreso.Date, "La detección no puede preceder al ingreso del lote.");
        Exigir(fecha.Date == AhoraColombia().Date || !string.IsNullOrWhiteSpace(dto.JustificacionDeteccionRetrospectiva),
            "Justifique la detección retrospectiva.");
        Exigir(lote.Estado != EstadoLoteProductoEnum.BAJA, "La unidad está dada de baja y no admite un reclamo.");
        Exigir(!await consultas.TieneReclamoAbiertoAsync(lote.IdLoteProducto, ct), "La unidad ya tiene un reclamo abierto o sin destino registrado.");
        await ValidarOrigenAsync(dto, lote, ct);
        return lote.IdProveedor.GetValueOrDefault();
    }

    private async Task ValidarOrigenAsync(RegistrarReclamoProveedorDto dto, LoteGarantiasDto lote, CancellationToken ct)
    {
        if (dto.Origen == OrigenGarantiaProveedorEnum.BODEGA)
        {
            Exigir(lote.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL && dto.IdGarantiaCliente is null
                && dto.IdSolicitudGarantia is null, "El reclamo de bodega debe corresponder a una unidad propia.");
            return;
        }

        Exigir(lote.Propiedad == PropiedadLoteProductoEnum.DEL_CLIENTE && dto.IdGarantiaCliente.HasValue,
            "El reclamo de cliente requiere una garantía vinculada a la unidad.");
        var garantia = Existente(await consultas.ObtenerClienteAsync(dto.IdGarantiaCliente.GetValueOrDefault(), ct));
        Exigir(garantia.Garantia.IdLoteProducto == lote.IdLoteProducto && garantia.Garantia.UnidadVerificada,
            "La garantía del cliente no cubre el serial indicado.");
        var solicitud = dto.IdSolicitudGarantia is int id ? await consultas.ObtenerSolicitudAsync(id, ct) : null;
        Exigir(solicitud is not null && solicitud.Resumen.IdGarantiaCliente == dto.IdGarantiaCliente
            && (solicitud.Resumen.FechaEntrega is null || await consultas.SustitucionDeSolicitudAsync(solicitud.Resumen.IdSolicitudGarantia, ct) is { Recibida: false }),
            "El reclamo de cliente requiere su solicitud de garantía, de la misma cobertura y sin entregar, o resuelta con un reemplazo.");
    }

    private GarantiaProveedor CrearReclamo(RegistrarReclamoProveedorDto dto, int proveedor, DateTime fecha) => new()
    {
        IdLoteProducto = dto.IdLoteProducto, IdProveedor = proveedor, IdGarantiaCliente = dto.IdGarantiaCliente,
        IdSolicitudGarantia = dto.IdSolicitudGarantia, Cantidad = 1, Origen = dto.Origen, MotivoReclamo = dto.MotivoReclamo.Trim(),
        Estado = EstadoGarantiaProveedorEnum.PENDIENTE_ENVIO, Observacion = dto.Observacion,
        FechaDeteccion = fecha, JustificacionDeteccionRetrospectiva = dto.JustificacionDeteccionRetrospectiva,
        IdUsuarioRegistro = Actor, FechaRegistro = DateTime.UtcNow, FechaUltimaModificacion = DateTime.UtcNow
    };

    public async Task<Guid> EnviarAsync(AgruparEnvioProveedorDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        Exigir(dto.Operacion != Guid.Empty && dto.Reclamos.Length <= 100
            && dto.Reclamos.Select(r => r.IdGarantiaProveedor).Distinct().Count() == dto.Reclamos.Length,
            "Indique hasta 100 reclamos distintos y una referencia de operación válida.");
        var fecha = FechaEfectiva(dto.FechaEnvio);
        var recursos = await RecursosDeReclamosAsync([.. dto.Reclamos.Select(r => r.IdGarantiaProveedor)], ct);
        return await EjecutarAsync(recursos.Append($"garantias:envio:{dto.Operacion:N}"), async () =>
        {
            var existente = await consultas.BuscarProveedorAsync(new(ReferenciaEnvio: dto.Operacion, Pagina: new(1, 100)), ct);
            if (existente.TotalCount > 0)
            {
                Exigir(existente.TotalCount == dto.Reclamos.Length && existente.Items.All(r => r.FechaEnvio == fecha)
                    && existente.Items.Select(r => r.IdGarantiaProveedor).ToHashSet()
                        .SetEquals(dto.Reclamos.Select(r => r.IdGarantiaProveedor)),
                    "La referencia de envío ya se usó para otro despacho.");
                return dto.Operacion;
            }
            await DespacharAsync(await CargarEnvioAsync(dto, fecha, ct), dto.Operacion, fecha, ct);
            return dto.Operacion;
        }, ct);
    }

    private async Task<List<GarantiaProveedor>> CargarEnvioAsync(AgruparEnvioProveedorDto dto, DateTime fecha, CancellationToken ct)
    {
        var reclamos = new List<GarantiaProveedor>();
        foreach (var item in dto.Reclamos)
        {
            Validar(item);
            var reclamo = Existente(await cambios.CargarProveedorAsync(item.IdGarantiaProveedor, ct));
            reclamos.Add(reclamo);
            ComprobarVersion(reclamo.Version, item.Version);
            Exigir(reclamo.Estado == EstadoGarantiaProveedorEnum.PENDIENTE_ENVIO && reclamo.FechaDeteccion <= fecha
                && reclamo.ReferenciaEnvio is null,
                "El reclamo no está pendiente de envío o la fecha no es válida.");
            var lote = Existente(await inventario.ObtenerLoteAsync(reclamo.IdLoteProducto, ct));
            Exigir(lote.IdProveedor == reclamo.IdProveedor && lote.EsIndividualizado, "La procedencia del lote cambió.");
            Exigir(reclamo.Origen == OrigenGarantiaProveedorEnum.CLIENTE
                || lote.Estado is EstadoLoteProductoEnum.DEFECTUOSO or EstadoLoteProductoEnum.EN_REVISION,
                $"Reporta primero el defecto de la unidad {lote.Serial}, en Existencias. Así sale de lo disponible.");
        }
        Exigir(reclamos.Select(r => r.IdProveedor).Distinct().Count() == 1, "Agrupe únicamente reclamos del mismo proveedor.");
        return reclamos;
    }

    private async Task DespacharAsync(List<GarantiaProveedor> reclamos, Guid operacion, DateTime fecha, CancellationToken ct)
    {
        await MoverAsync(OperacionInventario.EnviarAlProveedor, reclamos.Select(Unidad).ToList(),
            new(operacion, Actor, "Envío al proveedor por garantía", IdProveedor: reclamos[0].IdProveedor), ct);
        foreach (var reclamo in reclamos)
            MarcarEnviado(reclamo, operacion, fecha);
    }

    private static UnidadInventarioDto Unidad(GarantiaProveedor reclamo)
        => new(reclamo.IdLoteProducto, IdGarantiaProveedor: reclamo.IdGarantiaProveedor);

    // La unidad va en el bloqueo: Existencias y la anulación de compras toman el mismo antes de moverla.
    private async Task<IEnumerable<string>> RecursosDeReclamosAsync(int[] reclamos, CancellationToken ct)
    {
        _ = Actor;
        var unidades = await EjecutarConManejoPersistenciaAsync(() => cambios.UnidadesDeReclamosAsync(reclamos, ct));
        return reclamos.Select(r => $"garantias:reclamo:{r}").Concat(unidades.Select(u => $"garantias:lote:{u}"));
    }

    private void MarcarEnviado(GarantiaProveedor reclamo, Guid operacion, DateTime fecha)
    {
        reclamo.ReferenciaEnvio = operacion;
        reclamo.FechaEnvio = fecha;
        reclamo.IdUsuarioEnvio = Actor;
        reclamo.Estado = EstadoGarantiaProveedorEnum.ENVIADO;
        reclamo.FechaUltimaModificacion = DateTime.UtcNow;
        Auditar(nameof(GarantiaProveedor), reclamo.IdGarantiaProveedor, "Despacho", new { operacion, fecha, reclamo.Estado });
    }

    public Task AnularAsync(int id, AnularReclamoProveedorDto dto, CancellationToken ct = default)
        => CambiarReclamoAsync(id, dto, "Anulación", reclamo =>
        {
            Exigir(reclamo.Estado == EstadoGarantiaProveedorEnum.PENDIENTE_ENVIO && reclamo.FechaEnvio is null,
                "Solo se puede anular un reclamo pendiente de envío.");
            CerrarReclamo(reclamo, EstadoGarantiaProveedorEnum.ANULADA);
            return Task.FromResult<object>(new { dto.Motivo, reclamo.Estado });
        }, ct);

    public Task RegistrarProcesoAsync(int id, RegistrarProcesoProveedorDto dto, CancellationToken ct = default)
        => CambiarReclamoAsync(id, dto, "Procesamiento por proveedor", reclamo =>
        {
            Exigir(reclamo.Estado == EstadoGarantiaProveedorEnum.ENVIADO && reclamo.FechaEnvio.HasValue,
                "Solo un reclamo enviado puede pasar a en proceso.");
            reclamo.Estado = EstadoGarantiaProveedorEnum.EN_PROCESO;
            reclamo.Observacion = dto.Observacion ?? reclamo.Observacion;
            return Task.FromResult<object>(new { reclamo.Estado, dto.Observacion });
        }, ct);

    public Task RegistrarRespuestaAsync(int id, RegistrarRespuestaProveedorDto dto, CancellationToken ct = default)
        => CambiarReclamoAsync(id, dto, "Respuesta final", async reclamo =>
        {
            var fecha = FechaEfectiva(dto.FechaRespuesta);
            Exigir(reclamo.Estado is EstadoGarantiaProveedorEnum.ENVIADO or EstadoGarantiaProveedorEnum.EN_PROCESO
                && reclamo.FechaEnvio.HasValue && reclamo.FechaEnvio.Value <= fecha && reclamo.FechaRespuesta is null,
                "La respuesta requiere un reclamo despachado sin respuesta final previa.");
            await ValidarResolucionAsync(reclamo, dto, ct);
            if (reclamo.ReferenciaEnvio.HasValue && (dto.CostoEnvioAsignado.HasValue || dto.CostoRetornoAsignado.HasValue))
            {
                var grupo = await consultas.BuscarProveedorAsync(new(ReferenciaEnvio: reclamo.ReferenciaEnvio, Pagina: new(1, 1)), ct);
                Exigir(grupo.TotalCount <= 1, "Distribuya el total documentado desde el grupo de envío.");
            }
            reclamo.TipoResolucion = dto.TipoResolucion;
            reclamo.FechaRespuesta = fecha;
            reclamo.IdLoteProductoReemplazo = dto.IdLoteProductoReemplazo;
            reclamo.ReferenciaDocumentoCompensacion = dto.ReferenciaDocumentoCompensacion;
            reclamo.CostoEnvio = Importe(dto.CostoEnvioAsignado) ?? reclamo.CostoEnvio;
            reclamo.CostoRetorno = Importe(dto.CostoRetornoAsignado) ?? reclamo.CostoRetorno;
            reclamo.ValorRecuperado = Importe(dto.ValorRecuperadoDocumentado) ?? reclamo.ValorRecuperado;
            reclamo.Observacion = dto.Observacion ?? reclamo.Observacion;
            CerrarReclamo(reclamo, dto.TipoResolucion == TipoResolucionGarantiaProveedorEnum.RECHAZO
                ? EstadoGarantiaProveedorEnum.RECHAZADO : EstadoGarantiaProveedorEnum.RESUELTO);
            return new { dto.TipoResolucion, fecha, reclamo.Estado, dto.IdLoteProductoReemplazo,
                reclamo.CostoEnvio, reclamo.CostoRetorno, reclamo.ValorRecuperado, reclamo.ReferenciaDocumentoCompensacion };
        }, ct);

    private async Task ValidarResolucionAsync(GarantiaProveedor reclamo, RegistrarRespuestaProveedorDto dto, CancellationToken ct)
    {
        var compensacion = dto.TipoResolucion is TipoResolucionGarantiaProveedorEnum.NOTA_CREDITO
            or TipoResolucionGarantiaProveedorEnum.DEVOLUCION_DINERO;
        Exigir(!(compensacion || dto.ValorRecuperadoDocumentado.HasValue)
            || !string.IsNullOrWhiteSpace(dto.ReferenciaDocumentoCompensacion), "Indique el documento de la compensación.");
        if (dto.IdLoteProductoReemplazo is int idLote)
        {
            var reemplazo = Existente(await inventario.ObtenerLoteAsync(idLote, ct));
            var original = Existente(await inventario.ObtenerLoteAsync(reclamo.IdLoteProducto, ct));
            Exigir(dto.TipoResolucion == TipoResolucionGarantiaProveedorEnum.CAMBIO_FISICO
                && idLote != reclamo.IdLoteProducto && reemplazo.EsIndividualizado
                && reemplazo.IdProducto == original.IdProducto && reemplazo.Estado != EstadoLoteProductoEnum.BAJA,
                "El reemplazo debe identificar otra unidad verificada del producto.");
            Exigir(!await cambios.EsReemplazoDeOtroReclamoAsync(idLote, reclamo.IdGarantiaProveedor, ct),
                "Esa unidad ya figura como reemplazo en otro reclamo.");
        }
    }

    private static decimal? Importe(decimal? importe)
    {
        Exigir(importe is null || (importe >= 0 && importe <= 9_999_999_999_999_999.99m
            && decimal.Round(importe.Value, 2) == importe), "Indique un importe no negativo con hasta dos decimales.");
        return importe;
    }

    public Task RegistrarTransporteAgrupadoAsync(RegistrarTransporteAgrupadoDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        Exigir(dto.ReferenciaEnvio != Guid.Empty && (dto.TotalEnvioDocumentado.HasValue || dto.TotalRetornoDocumentado.HasValue),
            "Indique una referencia de envío y al menos un total documentado.");
        foreach (var asignacion in dto.Asignaciones)
            Validar(asignacion);
        ValidarDistribucion(dto.TotalEnvioDocumentado, dto.Asignaciones.Select(a => a.Envio));
        ValidarDistribucion(dto.TotalRetornoDocumentado, dto.Asignaciones.Select(a => a.Retorno));
        var recursos = dto.Asignaciones.Select(a => $"garantias:reclamo:{a.IdReclamo}")
            .Append($"garantias:envio:{dto.ReferenciaEnvio:N}");
        return EjecutarAsync(recursos, async () =>
        {
            await AplicarDistribucionAsync(dto, ct);
            return true;
        }, ct);
    }

    private static void ValidarDistribucion(decimal? total, IEnumerable<decimal?> importes)
    {
        var partes = importes.Select(Importe).ToArray();
        Exigir(total is null ? partes.All(p => p is null)
            : partes.All(p => p.HasValue) && partes.Sum() == Importe(total),
            "El total documentado debe coincidir con las asignaciones por unidad.");
    }

    private async Task AplicarDistribucionAsync(RegistrarTransporteAgrupadoDto dto, CancellationToken ct)
    {
        var grupo = await consultas.BuscarProveedorAsync(new(ReferenciaEnvio: dto.ReferenciaEnvio, Pagina: new(1, 100)), ct);
        Exigir(grupo.TotalCount == dto.Asignaciones.Length && grupo.Items.Select(r => r.IdProveedor).Distinct().Count() == 1
            && grupo.Items.Select(r => r.IdGarantiaProveedor).ToHashSet().SetEquals(dto.Asignaciones.Select(a => a.IdReclamo)),
            "El reparto debe incluir todos los reclamos del grupo una sola vez.");
        foreach (var asignacion in dto.Asignaciones.OrderBy(a => a.IdReclamo))
        {
            var reclamo = Existente(await cambios.CargarProveedorAsync(asignacion.IdReclamo, ct));
            ComprobarVersion(reclamo.Version, asignacion.Version);
            Exigir((!asignacion.Envio.HasValue || !reclamo.CostoEnvio.HasValue)
                && (!asignacion.Retorno.HasValue || !reclamo.CostoRetorno.HasValue), "El grupo ya tiene costos para ese concepto.");
            reclamo.CostoEnvio = asignacion.Envio ?? reclamo.CostoEnvio;
            reclamo.CostoRetorno = asignacion.Retorno ?? reclamo.CostoRetorno;
            reclamo.FechaUltimaModificacion = DateTime.UtcNow;
            Auditar(nameof(GarantiaProveedor), reclamo.IdGarantiaProveedor, "Distribución de transporte",
                new { dto.Documento, dto.ReferenciaEnvio, asignacion.Envio, asignacion.Retorno });
        }
    }

    public Task RegistrarRecepcionAsync(int id, RegistrarRecepcionProveedorDto dto, CancellationToken ct = default)
        => CambiarReclamoAsync(id, dto, ClaveOperacion($"recepcion:{id}", dto.Operacion), async reclamo =>
        {
            var fecha = FechaEfectiva(dto.FechaRecepcion);
            Exigir(reclamo.FechaEnvio <= fecha && reclamo.FechaRecepcion is null && reclamo.FechaDestinoEfectivo is null,
                "La recepción debe ser posterior al envío y registrarse una sola vez.");
            await MoverAsync(OperacionInventario.RecibirDelProveedor, [Unidad(reclamo)],
                new(dto.Operacion, Actor, "Regresa del proveedor, en revisión", IdProveedor: reclamo.IdProveedor), ct);
            reclamo.FechaRecepcion = fecha;
            return new { fecha };
        }, ct, HuellaSolicitud(new { dto.FechaRecepcion }));

    public Task RegistrarDestinoAsync(int id, RegistrarDestinoProveedorDto dto, CancellationToken ct = default)
        => CambiarReclamoAsync(id, dto, ClaveOperacion($"destino:{id}", dto.Operacion), async reclamo =>
        {
            var fecha = FechaEfectiva(dto.FechaDestinoEfectivo);
            Exigir(reclamo.FechaRespuesta <= fecha && reclamo.DestinoFisico is null,
                "El destino requiere una respuesta final y se registra una sola vez.");
            Exigir(dto.DestinoFisico == DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR
                ? reclamo.FechaRecepcion is null : reclamo.FechaRecepcion <= fecha,
                "El destino no coincide con la recepción de la unidad.");
            await AplicarDestinoAsync(reclamo, dto.DestinoFisico.GetValueOrDefault(), dto.Operacion, ct);
            reclamo.DestinoFisico = dto.DestinoFisico;
            reclamo.FechaDestinoEfectivo = fecha;
            return new { fecha, reclamo.DestinoFisico };
        }, ct, HuellaSolicitud(new { dto.DestinoFisico, dto.FechaDestinoEfectivo }));

    private async Task AplicarDestinoAsync(
        GarantiaProveedor reclamo, DestinoFisicoGarantiaProveedorEnum destino, Guid operacion, CancellationToken ct)
    {
        var unidad = Existente(await inventario.ObtenerLoteAsync(reclamo.IdLoteProducto, ct));
        var autorizaBaja = contexto.EsAdministrador || (unidad.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
            && await consultas.SustitucionDeUnidadAsync(unidad.IdLoteProducto, ct) is null);
        Exigir(DestinosProveedor.Permitidos(reclamo.FechaRecepcion.HasValue, unidad.Propiedad, reclamo.TipoResolucion, autorizaBaja).Contains(destino),
            "Ese destino no corresponde. La unidad de un cliente vuelve a él: si ya recibió su reemplazo y la entrega, registra primero en su garantía que pasa a ser del negocio. La del negocio queda en el local o se da de baja, y si se recibió por una garantía esa baja la autoriza el Administrador. También si el proveedor se la queda sin dar nada a cambio.");
        if (destino == DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL)
        {
            // Retornar al local no mueve la unidad: ya está en revisión desde que se recibió.
            Exigir(unidad.Estado == EstadoLoteProductoEnum.EN_REVISION,
                "La unidad no está en revisión. Comprueba su recepción.");
            return;
        }
        // Si el proveedor se la queda, al cliente hay que darle un reemplazo, y eso exige la garantía aprobada.
        if (destino == DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR && reclamo.IdSolicitudGarantia is int solicitud)
            Exigir((await cambios.CargarSolicitudAsync(solicitud, ct))?.Decision == CoberturaGarantiaEnum.APROBADA,
                "El proveedor solo se puede quedar con la unidad de un cliente si la garantía está aprobada.");
        var (movimiento, motivo) = destino switch
        {
            DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR => (OperacionInventario.DejarAlProveedor, "El proveedor se queda con la unidad"),
            DestinoFisicoGarantiaProveedorEnum.BAJA_DEFINITIVA => (OperacionInventario.DescartarDeGarantia, "Baja al volver del proveedor"),
            _ => (await cambios.SalioEnOrdenAsync(reclamo.IdLoteProducto, ct)
                ? OperacionInventario.DevolverUsada : OperacionInventario.DevolverVendida, "Vuelve al cliente")
        };
        await MoverAsync(movimiento, [Unidad(reclamo)], new(operacion, Actor, motivo, IdProveedor: reclamo.IdProveedor), ct);
    }

    private async Task CambiarReclamoAsync(int id, CambioVersionadoGarantiaDto dto, string operacion,
        Func<GarantiaProveedor, Task<object>> aplicar, CancellationToken ct, string? huella = null)
    {
        Validar(dto);
        await EjecutarAsync(await RecursosDeReclamosAsync([id], ct), async () =>
        {
            if (huella is not null && await BuscarReintentoAsync(operacion, huella, ct) is not null)
                return true;
            var reclamo = Existente(await cambios.CargarProveedorAsync(id, ct));
            ComprobarVersion(reclamo.Version, dto.Version);
            var anterior = reclamo.Estado;
            var datos = await aplicar(reclamo);
            reclamo.FechaUltimaModificacion = DateTime.UtcNow;
            var auditoria = Auditar(nameof(GarantiaProveedor), id, operacion,
                huella is null ? datos : new { HuellaSolicitud = huella, Datos = datos });
            auditoria.ValoresAnteriores = System.Text.Json.JsonSerializer.Serialize(new { Estado = anterior });
            return true;
        }, ct);
    }

    private void CerrarReclamo(GarantiaProveedor reclamo, EstadoGarantiaProveedorEnum estado)
    {
        reclamo.Estado = estado;
        reclamo.IdUsuarioCierre = Actor;
        reclamo.FechaCierre = DateTime.UtcNow;
    }
}
