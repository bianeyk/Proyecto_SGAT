using SGAT.Application.DTOs.Garantias;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Reclamación de algo que no tiene su garantía en SGAT: una línea facturada, una orden entregada o un documento externo.
// Se recibe y se diagnostica igual, y conserva su fecha de presentación. Para aprobarla hay que reconocer antes la garantía.
public sealed partial class GestionGarantiasService
{
    public Task<int> RegistrarSolicitudSinGarantiaAsync(RegistrarSolicitudSinGarantiaDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var clave = ClaveOperacion("solicitud-linea", dto.Operacion);
        var huella = HuellaSolicitud(new { dto.IdFacturaDetalle, dto.IdEquipo, dto.FallaReportada, dto.EstadoFisico, dto.Accesorios });
        return RecibirAsync([BloqueoOrden.Factura(dto.IdFactura)], clave, huella, async () =>
        {
            var linea = Existente((await consultas.ConsultarLineasFacturaAsync(dto.IdFactura, ct))
                .SingleOrDefault(l => l.IdFacturaDetalle == dto.IdFacturaDetalle));
            Exigir(linea.Impedimento is null, linea.Impedimento ?? "");
            Exigir(linea.IdOrden.HasValue || dto.IdEquipo is null, "Una venta directa se recibe sin equipo.");
            var idEquipo = linea.IdOrden is int orden ? await EquipoDeOrdenAsync(orden, linea.IdCliente, dto.IdEquipo, ct) : null;
            var solicitud = await ConstruirSolicitudAsync(dto, linea.IdCliente, idEquipo, ct);
            solicitud.IdFacturaDetalle = linea.IdFacturaDetalle;
            // La garantía de ese servicio es la general de la orden: así no se recibe dos veces por dos caminos.
            if (linea.EsServicioDeOrden) solicitud.IdOrdenServicioOrigen = linea.IdOrden;
            return solicitud;
        }, ct);
    }

    public Task<int> RegistrarSolicitudDeOrdenAsync(RegistrarSolicitudDeOrdenDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var clave = ClaveOperacion("solicitud-orden", dto.Operacion);
        var huella = HuellaSolicitud(new { dto.IdOrden, dto.IdEquipo, dto.FallaReportada, dto.EstadoFisico, dto.Accesorios });
        return RecibirAsync([RegistroTaller.Bloqueo(dto.IdOrden)], clave, huella, async () =>
        {
            var orden = Existente(await consultas.ConsultarOrdenReclamableAsync(dto.IdOrden, ct));
            Exigir(orden.Impedimento is null, orden.Impedimento ?? "");
            var idEquipo = await EquipoDeOrdenAsync(orden.IdOrden, orden.IdCliente, dto.IdEquipo, ct);
            var solicitud = await ConstruirSolicitudAsync(dto, orden.IdCliente, idEquipo, ct);
            solicitud.IdOrdenServicioOrigen = orden.IdOrden;
            return solicitud;
        }, ct);
    }

    public Task<int> RegistrarSolicitudConSoporteAsync(RegistrarSolicitudConSoporteDto dto, CancellationToken ct = default)
    {
        Validar(dto);
        var tipo = dto.TipoSoporte!.Value;
        var referencia = dto.ReferenciaSoporte.Trim();
        var clave = ClaveOperacion("solicitud-soporte", dto.Operacion);
        var huella = HuellaSolicitud(new { dto.IdCliente, tipo, referencia, dto.IdEquipo, dto.FallaReportada, dto.EstadoFisico, dto.Accesorios });
        return RecibirAsync([BloqueoSoporte(referencia)], clave, huella, async () =>
        {
            Existente(await consultas.ConsultarReclamanteAsync(dto.IdCliente, ct));
            Exigir(dto.IdEquipo is not int equipo || await cambios.EquipoCorrespondeAsync(equipo, dto.IdCliente, ct),
                "El equipo debe ser de ese cliente.");
            var solicitud = await ConstruirSolicitudAsync(dto, dto.IdCliente, dto.IdEquipo, ct);
            solicitud.TipoSoporte = tipo;
            solicitud.ReferenciaSoporte = referencia;
            await ExigirSoporteLibreAsync(solicitud, ct);
            return solicitud;
        }, ct);
    }

    private static string BloqueoSoporte(string? referencia) => $"garantias:soporte:{SinSeparadores(referencia)}";

    // "FV-123", "fv 123" y "FV123" son el mismo documento.
    private static string SinSeparadores(string? referencia) =>
        string.Concat((referencia ?? "").Where(c => !" -./_#".Contains(c))).ToUpperInvariant();

    private async Task ExigirSoporteLibreAsync(SolicitudGarantia solicitud, CancellationToken ct)
    {
        var referencia = SinSeparadores(solicitud.ReferenciaSoporte);
        Exigir(referencia.Length >= 3, "Escribe la referencia completa del documento.");
        Exigir(!await cambios.DocumentoDeSgatAsync(referencia, ct),
            "Ese documento está en SGAT. Búscalo y recibe la reclamación desde su factura o su orden.");
        Exigir(!await cambios.SoporteUsadoAsync(solicitud, referencia, ct),
            "Otra reclamación ya usa ese documento. Si ya tiene garantía, recíbela desde ella. Si cubre otro artículo, agrega el ítem a la referencia.");
    }

    public async Task ReconocerGarantiaAsync(int id, ReconocerGarantiaDto dto, CancellationToken ct = default)
    {
        _ = Actor;
        Validar(dto);
        var leida = Existente(await EjecutarConManejoPersistenciaAsync(() => consultas.ObtenerSolicitudAsync(id, ct)));
        // El origen de una solicitud no cambia, así que se puede bloquear antes de abrir la transacción.
        var origen = leida.IdFactura is int factura && leida.IdFacturaDetalle.HasValue ? BloqueoOrden.Factura(factura)
            : leida.IdOrdenOrigen is int orden ? RegistroTaller.Bloqueo(orden) : BloqueoSoporte(leida.ReferenciaSoporte);
        await EjecutarAsync([origen, $"garantias:solicitud:{id}"], async () =>
        {
            var solicitud = await CargarSolicitudVersionadaAsync(id, dto.Version, ct);
            var reconocimiento = await ReconocimientosGarantia.DeAsync(consultas, Existente(await consultas.ObtenerSolicitudAsync(id, ct)), ct);
            Exigir(reconocimiento is not null, "Solo se reconoce la garantía de una solicitud sin decidir que no la tenga.");
            Exigir(contexto.EsAdministrador || !reconocimiento!.SoloAdministrador,
                "SGAT no tiene registrada esta entrega. Solo el Administrador puede reconocer la garantía.");
            if (reconocimiento!.ConSoporteExterno) await ComprobarSoporteAsync(solicitud, dto.ReferenciaSoporte, ct);
            var concepto = Elegir(reconocimiento, dto.IdLoteProducto);
            if (reconocimiento.ConSoporteExterno) concepto = concepto with { Condicion = CondicionAmparada(dto.Ampara) };
            if (concepto.ConGarantia)
                VincularGarantia(solicitud, concepto, dto.Sustento.Trim());
            else
                await CrearReconocidaAsync(solicitud, reconocimiento, concepto, dto, ct);
            return true;
        }, ct);
    }

    private async Task ComprobarSoporteAsync(SolicitudGarantia solicitud, string? confirmada, CancellationToken ct)
    {
        Exigir(string.Equals(confirmada?.Trim(), solicitud.ReferenciaSoporte, StringComparison.OrdinalIgnoreCase),
            "La referencia no coincide con la que se recibió. Cópiala del documento original.");
        await ExigirSoporteLibreAsync(solicitud, ct);
    }

    private static CondicionProductoEnum? CondicionAmparada(string? ampara)
    {
        if (ampara == "SERVICIO") return null;
        Exigir(Enum.GetNames<CondicionProductoEnum>().Contains(ampara), "Indica si el documento ampara un servicio o un producto, y su condición.");
        return Enum.Parse<CondicionProductoEnum>(ampara!);
    }

    private static ConceptoReconocibleDto Elegir(ReconocimientoDto reconocimiento, int? idLoteProducto)
    {
        var conceptos = reconocimiento.Conceptos;
        Exigir(conceptos.Count > 0, "Sus garantías ya tienen su propia solicitud. Esta solo se puede rechazar.");
        return conceptos.Count == 1 && idLoteProducto is null ? conceptos[0]
            : conceptos.SingleOrDefault(c => c.IdLoteProducto == idLoteProducto)
                ?? throw new GarantiaOperacionException("Selecciona qué se reconoce: el servicio general o uno de los repuestos.");
    }

    // La garantía se registró después de recibir la reclamación, o el cliente reclamó una que ya existía.
    private void VincularGarantia(SolicitudGarantia solicitud, ConceptoReconocibleDto concepto, string sustento)
    {
        solicitud.IdGarantiaCliente = concepto.IdGarantiaLibre;
        Anotar(solicitud, "Garantía vinculada", $"{concepto.Nombre} ya tenía la garantía #{concepto.IdGarantiaLibre}. {sustento}");
    }

    private async Task CrearReconocidaAsync(SolicitudGarantia solicitud, ReconocimientoDto reconocimiento,
        ConceptoReconocibleDto concepto, ReconocerGarantiaDto dto, CancellationToken ct)
    {
        // Lo que SGAT ya sabe no se cambia.
        Exigir(reconocimiento.FechaEntrega is null || dto.FechaEntrega is null, "La fecha de entrega ya está registrada y no se cambia.");
        Exigir(concepto.GarantiaDias is null || dto.GarantiaDias is null, "Los días de garantía ya están registrados y no se cambian.");
        var dias = concepto.GarantiaDias ?? DiasReconocidos(dto.GarantiaDias, concepto.Condicion);
        var entrega = reconocimiento.FechaEntrega ?? FechaEfectiva(dto.FechaEntrega);
        Exigir(entrega <= solicitud.FechaRecepcion, "La entrega no puede ser posterior a la recepción de esta solicitud.");
        var garantia = new GarantiaCliente
        {
            IdFacturaDetalle = concepto.IdFacturaDetalle, IdLoteProducto = concepto.IdLoteProducto, IdOrdenServicioOrigen = concepto.IdOrden,
            NumeroUnidad = concepto.NumeroUnidad, IdSolicitudOrigen = solicitud.IdSolicitudGarantia, Condicion = concepto.Condicion,
            FechaInicio = entrega, GarantiaDias = dias, Estado = EstadoGarantiaEnum.ACTIVA, Observaciones = dto.Sustento.Trim()
        };
        cambios.Agregar(garantia);
        await cambios.GuardarCambiosAsync(ct);
        solicitud.IdGarantiaCliente = garantia.IdGarantiaCliente;
        var quien = contexto.EsAdministrador ? "el Administrador" : "el Gerente";
        string Fuente(bool registrado) => registrado ? "registro de SGAT" : $"indicado por {quien}";
        Anotar(solicitud, "Garantía reconocida", $"{concepto.Nombre}. Soporte: {reconocimiento.Origen}. "
            + $"Entrega: {entrega:dd/MM/yyyy} ({Fuente(reconocimiento.FechaEntrega.HasValue)}). "
            + $"Plazo: {dias} días ({Fuente(concepto.GarantiaDias.HasValue)}). Motivo: {garantia.Observaciones}");
    }

    private int DiasReconocidos(int? dias, CondicionProductoEnum? condicion)
    {
        Exigir(dias.HasValue, "Indica los días de garantía que se ofrecieron.");
        try
        {
            politica.Exigir(dias.GetValueOrDefault(), condicion);
        }
        catch (ArgumentException error)
        {
            throw new GarantiaOperacionException(error.Message);
        }
        return dias.GetValueOrDefault();
    }
}
