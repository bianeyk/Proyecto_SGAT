using System.Globalization;
using System.Text.Json;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Cartera;
using SGAT.Application.Services.Garantias;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public sealed class FacturaService(
    IFacturaRepository facturas, IFactusService factus, IVinculoOrdenFactura? vinculos = null,
    IVentaUnidades? ventas = null, IPoliticaGarantia? politica = null, ICobrosFactura? cobros = null) : IFacturaService
{
    private readonly IPoliticaGarantia plazos = politica ?? PoliticaGarantia.Predeterminada;

    public async Task<IEnumerable<FacturaDto>> GetTodasAsync() =>
        (await facturas.GetTodasConDetallesAsync(default)).Select(Mapear);

    public async Task<FacturaDto?> GetByIdAsync(int id)
    {
        var factura = await facturas.GetConDetallesAsync(id);
        return factura is null ? null : Mapear(factura);
    }

    public async Task<IEnumerable<FacturaDto>> GetPendientesAsync() =>
        (await facturas.GetPendientesAsync()).Select(Mapear);

    public Task<IReadOnlyList<Cliente>> ClientesActivosAsync(CancellationToken cancellationToken) =>
        facturas.GetClientesActivosAsync(cancellationToken);

    public Task<IReadOnlyList<Producto>> ProductosActivosAsync(CancellationToken cancellationToken) =>
        facturas.GetProductosActivosAsync(cancellationToken);

    public Task<IReadOnlyList<OrdenFacturableDto>> OrdenesFacturablesAsync(CancellationToken cancellationToken) =>
        Vinculos.FacturablesAsync(cancellationToken);

    private IVinculoOrdenFactura Vinculos =>
        vinculos ?? throw new InvalidOperationException("El vínculo con órdenes de servicio no está disponible.");

    private IVentaUnidades Ventas =>
        ventas ?? throw new InvalidOperationException("La venta de productos no está disponible.");

    public Task<IReadOnlyList<UnidadDisponibleDto>> UnidadesDisponiblesAsync(int idProducto, CancellationToken cancellationToken) =>
        Ventas.DisponiblesAsync(idProducto, cancellationToken);

    public Task EntregarProductosAsync(int id, string idUsuario) => Ventas.EntregarAsync(id, idUsuario, default);

    public async Task<FacturaDto> CrearAsync(CrearFacturaDto dto, string idUsuarioCrea)
    {
        Validar(dto, idUsuarioCrea);
        await CompletarPlazosAsync(dto);
        AgruparProductos(dto);
        if (dto.Operacion == Guid.Empty)
            throw new ArgumentException("El formulario no es válido. Ábrelo de nuevo.");
        if (await FacturaDeOperacionAsync(dto) is int existente)
            return Repetida(await ObtenerEditableAsync(existente), ConstruirFactura(dto, idUsuarioCrea), dto);
        await ValidarInventarioAsync(dto, default);
        var cliente = await facturas.GetClienteActivoAsync(dto.IdCliente, default)
            ?? throw new ArgumentException("Selecciona un cliente válido.");
        await UsarVencimientoDeOrdenAsync(dto);
        var factura = ConstruirFactura(dto, idUsuarioCrea);
        ExigirVencimiento(factura, dto.AbonoInicial);
        await GuardarConOrdenAsync(factura, idUsuarioCrea, () => $"Factura {factura.NumeroFactura} registrada.", dto, dto.Operacion);
        if (dto.FacturaElectronica)
            await EnviarAFactusAsync(factura, CrearSolicitudFactus(factura, dto, cliente), default);
        return Mapear(factura);
    }

    public async Task<FacturaDto> ActualizarAsync(int id, CrearFacturaDto dto, string idUsuario)
    {
        Validar(dto, idUsuario);
        await ValidarInventarioAsync(dto, default);
        var factura = await ObtenerEditableAsync(id);
        if (factura.ReferenciaFactus is not null && EsValidada(factura))
            throw new InvalidOperationException("Una factura validada por DIAN no se puede editar; corrígela con una nota crédito o débito.");

        // Editar rehace el saldo. Con pagos se perdería lo pagado, y una anulada volvería a estar vigente.
        if (factura.Estado != EstadoFacturaEnum.PENDIENTE || TieneCobros(factura))
            throw new InvalidOperationException("Solo se edita una factura pendiente y sin pagos.");
        if (dto.AbonoInicial != 0)
            throw new ArgumentException("Al editar no se reciben pagos. Guarda la factura y regístralo en sus pagos.");
        // Sus movimientos de inventario apuntan a estas líneas, así que no se reemplazan.
        if (TieneUnidades(factura))
            throw new InvalidOperationException("Una factura con productos del inventario no se edita. Anúlala y registra otra.");
        if (TieneGarantias(factura)) throw new InvalidOperationException(GarantiaIniciada);
        await ExigirSinReclamacionesAsync(id);
        // Factus la eliminaría antes de saber si hay unidades, y quedaría viva solo en SGAT.
        if (factura.ReferenciaFactus is not null && VendeProductos(dto))
            throw new InvalidOperationException("No se agregan productos a una factura electrónica ya enviada. Anúlala y registra otra.");

        // La orden se comprueba antes de tocar la factura electrónica pendiente.
        dto.IdOrdenServicio = ConservarOrden(factura, dto.IdOrdenServicio);
        await CompletarPlazosAsync(dto);
        AgruparProductos(dto);
        await UsarVencimientoDeOrdenAsync(dto);
        var pedida = ConstruirFactura(dto, idUsuario, factura.MetodoPago);
        ExigirVencimiento(pedida, 0);
        if (dto.IdOrdenServicio is int idOrden)
            await Vinculos.ComprobarAsync(idOrden, Leida(factura) with
                { IdCliente = dto.IdCliente, Total = pedida.Total, ConProductos = VendeProductos(dto) }, default);

        if (factura.ReferenciaFactus is not null)
        {
            var eliminacion = await factus.EliminarNoValidadaAsync(factura.ReferenciaFactus, default);
            if (eliminacion.CodigoHttp is < 200 or >= 300)
                throw new InvalidOperationException("Factus no permitió eliminar la factura pendiente. No se guardaron los cambios.");
        }

        var cliente = await facturas.GetClienteActivoAsync(dto.IdCliente, default)
            ?? throw new ArgumentException("Selecciona un cliente válido.");
        facturas.RetirarDetalles(factura);
        AplicarCambios(factura, dto, idUsuario);
        factura.ReferenciaFactus = dto.FacturaElectronica ? factura.NumeroFactura : null;
        factura.NumeroFacturaFactus = null;
        factura.EstadoFacturaFactus = dto.FacturaElectronica ? "PENDIENTE" : null;
        factura.CufeFactus = null;
        factura.RespuestaFactus = null;
        factura.SolicitudFactusJson = null;
        await GuardarConOrdenAsync(factura, idUsuario, () => $"Factura {factura.NumeroFactura} actualizada.", dto);
        if (dto.FacturaElectronica)
            await EnviarAFactusAsync(factura, CrearSolicitudFactus(factura, dto, cliente), default);
        return Mapear(factura);
    }

    public async Task<FacturaDto> ReintentarFacturaElectronicaAsync(int id, CancellationToken cancellationToken)
    {
        var factura = await ObtenerEditableAsync(id);
        if (!factura.FacturaElectronicaSolicitada || string.IsNullOrWhiteSpace(factura.SolicitudFactusJson))
            throw new InvalidOperationException("La factura no tiene una solicitud electrónica pendiente para reintentar.");
        if (factura.Estado == EstadoFacturaEnum.ANULADA)
            throw new InvalidOperationException("La factura está anulada. Registra otra.");
        if (EsValidada(factura))
            throw new InvalidOperationException("La factura ya fue validada por DIAN.");

        var respuesta = await factus.CrearYValidarAsync(
            JsonDocument.Parse(factura.SolicitudFactusJson).RootElement, cancellationToken);
        if (respuesta.CodigoHttp == 409 && factura.ReferenciaFactus is not null)
        {
            var eliminacion = await factus.EliminarNoValidadaAsync(factura.ReferenciaFactus, cancellationToken);
            if (eliminacion.CodigoHttp is >= 200 and < 300)
                respuesta = await factus.CrearYValidarAsync(
                    JsonDocument.Parse(factura.SolicitudFactusJson).RootElement, cancellationToken);
        }
        AplicarRespuestaFactus(factura, respuesta);
        await facturas.PersistirAsync(factura, cancellationToken);
        return Mapear(factura);
    }

    public async Task<bool> AnularAsync(int id, string idUsuario)
    {
        var factura = await ObtenerEditableAsync(id);
        if (EsValidada(factura))
            throw new InvalidOperationException("Una factura validada debe corregirse con una nota crédito o débito.");
        // Devolver o corregir un pago todavía no está definido (RF-CAR-07).
        if (TieneCobros(factura))
            throw new InvalidOperationException("La factura tiene pagos registrados y no se puede anular.");
        // La devolución de una venta todavía no está definida (RF-VEN-08).
        if (TieneUnidades(factura) && !PorEntregar(factura) && factura.Estado != EstadoFacturaEnum.ANULADA)
            throw new InvalidOperationException("Los productos de esta factura ya se entregaron. No se puede anular.");
        if (factura.IdOrdenServicio is int idOrden) await Vinculos.ExigirAbiertaAsync(idOrden, default);
        await ExigirSinReclamacionesAsync(id);
        if (factura.ReferenciaFactus is not null)
        {
            var respuesta = await factus.EliminarNoValidadaAsync(factura.ReferenciaFactus, default);
            if (respuesta.CodigoHttp is < 200 or >= 300
                && !(respuesta.CodigoHttp == 404 && await NoExisteEnFactusAsync(factura.ReferenciaFactus)))
                throw new InvalidOperationException("Factus rechazó la eliminación de la factura pendiente.");
        }
        factura.Estado = EstadoFacturaEnum.ANULADA;
        // Las garantías de una orden entregada siguen vigentes: no dependen de la factura.
        await RetirarDeOrdenAsync(factura, idUsuario, $"Factura {factura.NumeroFactura} anulada.",
            async () =>
            {
                // Otra vez, ya con los bloqueos: pudo llegar una reclamación mientras respondía Factus.
                if (TieneGarantias(factura))
                    await Vinculos.TomarGarantiasAsync(Garantias(factura).Select(g => g.IdGarantiaCliente));
                await ExigirSinReclamacionesAsync(id);
                if (TieneUnidades(factura)) await Ventas.LiberarAsync(factura, idUsuario, default);
                await facturas.PersistirAsync(factura, default);
            });
        return true;
    }

    private async Task ExigirSinReclamacionesAsync(int id)
    {
        if (await facturas.TieneReclamacionesAsync(id, default))
            throw new InvalidOperationException("Esta factura ya tiene una reclamación de garantía. No se puede cambiar, anular ni eliminar.");
    }

    // Una factura que Factus rechazó nunca se creó allá. Solo se da por inexistente si su lista también lo confirma.
    private async Task<bool> NoExisteEnFactusAsync(string referencia)
    {
        var lista = await factus.ListarAsync(
            new Dictionary<string, string?> { ["filter[reference_code]"] = referencia }, default);
        return lista.CodigoHttp == 200 && lista.Contenido.ValueKind == JsonValueKind.Object
            && lista.Contenido.TryGetProperty("data", out var datos) && datos.ValueKind == JsonValueKind.Object
            && datos.TryGetProperty("pagination", out var pagina) && pagina.ValueKind == JsonValueKind.Object
            && pagina.TryGetProperty("total", out var total) && total.ValueKind == JsonValueKind.Number && total.GetInt32() == 0;
    }

    public async Task<bool> EliminarAsync(int id, string idUsuario)
    {
        var factura = await ObtenerEditableAsync(id);
        if (EsValidada(factura))
            throw new InvalidOperationException("Una factura validada no se puede eliminar.");
        if (TieneCobros(factura))
            throw new InvalidOperationException("La factura tiene pagos registrados y no se puede eliminar.");
        if (TieneUnidades(factura))
            throw new InvalidOperationException("Una factura con productos del inventario no se elimina. Anúlala.");
        if (TieneGarantias(factura)) throw new InvalidOperationException(GarantiaIniciada);
        await ExigirSinReclamacionesAsync(id);
        if (await facturas.TieneUltimoNumeroAsync(factura.NumeroFactura))
            throw new InvalidOperationException("Es la última factura: eliminarla liberaría su número. Anúlala.");
        if (factura.IdOrdenServicio is int idOrden) await Vinculos.ExigirAbiertaAsync(idOrden, default);
        if (factura.ReferenciaFactus is not null)
        {
            var respuesta = await factus.EliminarNoValidadaAsync(factura.ReferenciaFactus, default);
            if (respuesta.CodigoHttp is < 200 or >= 300)
                throw new InvalidOperationException("Factus rechazó la eliminación de la factura pendiente.");
        }
        await RetirarDeOrdenAsync(factura, idUsuario, $"Factura {factura.NumeroFactura} eliminada.", async () =>
        {
            await ExigirSinReclamacionesAsync(id);
            facturas.RetirarDetalles(factura);
            facturas.Delete(factura);
            await facturas.SaveChangesAsync();
        });
        return true;
    }

    // Cambia solo el dato local, así que sirve también para una factura ya validada por la DIAN.
    public async Task VincularOrdenAsync(int id, int idOrden, string idUsuario)
    {
        if (string.IsNullOrWhiteSpace(idUsuario)) throw new ArgumentException("Usuario no válido.");
        var factura = await ObtenerEditableAsync(id);
        if (factura.Estado == EstadoFacturaEnum.ANULADA)
            throw new InvalidOperationException("Una factura anulada no se vincula a una orden.");
        if (factura.IdOrdenServicio.HasValue)
            throw new InvalidOperationException("La factura ya está vinculada a una orden.");
        await ExigirSinReclamacionesAsync(id);
        factura.IdOrdenServicio = idOrden;
        foreach (var pago in factura.PagosCartera) pago.IdOrdenServicio = idOrden;
        await GuardarConOrdenAsync(factura, idUsuario, () => $"Factura {factura.NumeroFactura} vinculada a la orden.");
    }

    // Para las facturas guardadas con cero días: sin este dato no se entregan. No cambia nada en Factus.
    public async Task DefinirGarantiaAsync(int id, int dias, string idUsuario)
    {
        if (string.IsNullOrWhiteSpace(idUsuario)) throw new ArgumentException("Usuario no válido.");
        var factura = await ObtenerEditableAsync(id);
        if (!FaltaGarantia(factura))
            throw new InvalidOperationException(GarantiaDefinida);
        foreach (var linea in factura.Detalles.Where(d => d.GarantiaDias is null)) plazos.Exigir(dias, linea.Producto?.Condicion);
        await ExigirSinReclamacionesAsync(id);
        factura.GarantiaDias = dias;
        await RetirarDeOrdenAsync(factura, idUsuario, $"Factura {factura.NumeroFactura}: garantía de {dias} días.",
            async () =>
            {
                await ExigirSinReclamacionesAsync(id);
                if (await facturas.GarantiaDiasGuardadaAsync(id, default) > 0) throw new InvalidOperationException(GarantiaDefinida);
                await facturas.PersistirAsync(factura, default);
            });
    }

    private static bool FaltaGarantia(Factura factura) =>
        factura.GarantiaDias <= 0 && factura.Estado != EstadoFacturaEnum.ANULADA && (PorEntregar(factura)
            ? factura.Detalles.Any(d => d.IdLoteProducto.HasValue && d.GarantiaDias is null)
            : !TieneUnidades(factura) && factura.IdOrdenServicio is null);

    // Una factura vinculada no cambia de orden: se anula y se registra otra.
    private static int? ConservarOrden(Factura factura, int? solicitada) =>
        factura.IdOrdenServicio is null || solicitada is null || solicitada == factura.IdOrdenServicio
            ? factura.IdOrdenServicio ?? solicitada
            : throw new InvalidOperationException("La factura ya está vinculada a otra orden.");

    // Al crear, lo recibido queda como pago en la misma transacción. Los pagos que tenga la orden se enlazan siempre.
    private Task GuardarConOrdenAsync(
        Factura factura, string usuario, Func<string> nota, CrearFacturaDto? venta = null, Guid? operacion = null)
    {
        Func<Task> persistir = async () =>
        {
            // Editar reemplaza las líneas, y vincular una orden entregada crea garantías: con una reclamación no se puede.
            if (factura.IdFactura != 0) await ExigirSinReclamacionesAsync(factura.IdFactura);
            await NumerarYPersistirAsync(factura);
        };
        Func<Task> cobrar = cobros is not null
            ? () => cobros.AplicarAsync(factura, new(venta?.AbonoInicial ?? 0, factura.MetodoPago.ToString(),
                venta?.ReferenciaPago, venta?.ObservacionPago, usuario, operacion), persistir, default)
            : venta is { AbonoInicial: > 0 } ? throw new InvalidOperationException("El registro de pagos no está disponible.") : persistir;
        Func<Task> guardar = venta is not null && VendeProductos(venta)
            ? () => Ventas.ReservarAsync(factura, new(venta.Operacion, usuario, Elegidas(venta)), cobrar, default)
            : cobrar;
        return factura.IdOrdenServicio is int idOrden
            ? Vinculos.GuardarAsync(idOrden, Leida(factura), nota, usuario, guardar, default)
            : GuardarSinOrdenAsync(factura, guardar);
    }

    // El mismo formulario enviado dos veces lleva a la misma factura, salvo que se haya cambiado algo.
    private static FacturaDto Repetida(Factura guardada, Factura pedida, CrearFacturaDto dto) =>
        guardada.Estado == EstadoFacturaEnum.ANULADA
            ? throw new InvalidOperationException($"Este formulario registró la factura {guardada.NumeroFactura}, que ya está anulada. Abre uno nuevo.")
        : guardada.IdCliente == pedida.IdCliente && guardada.IdOrdenServicio == pedida.IdOrdenServicio
            && guardada.Total == pedida.Total && guardada.FacturaElectronicaSolicitada == pedida.FacturaElectronicaSolicitada
            && Contenido(guardada).SequenceEqual(Contenido(pedida)) && CobroRegistrado(guardada, pedida, dto)
            ? Mapear(guardada)
            : throw new InvalidOperationException(
                $"Este formulario ya registró la factura {guardada.NumeroFactura} con otros datos. Consúltala antes de crear otra.");

    // Un pago escrito al reenviar no se puede perder en silencio.
    private static bool CobroRegistrado(Factura guardada, Factura pedida, CrearFacturaDto dto) =>
        dto.AbonoInicial == 0 || guardada.PagosCartera.Any(p => p.Abono == dto.AbonoInicial && p.MetodoPago == pedida.MetodoPago
            && p.Referencia == ReglasPago.Opcional(dto.ReferenciaPago) && p.FechaPago.Date == pedida.FechaFactura.Date);

    private static IEnumerable<(string, int, decimal, int, int)> Contenido(Factura factura) =>
        factura.Detalles.Select(d => (d.Tipo, d.IdProducto ?? 0, d.PrecioUnitario, d.Cantidad, d.GarantiaDias ?? 0)).Order();

    private async Task NumerarYPersistirAsync(Factura factura)
    {
        if (factura.IdFactura == 0)
        {
            if (vinculos is not null) await vinculos.TomarNumeracionAsync();
            factura.NumeroFactura = await facturas.GenerarNumeroFacturaAsync();
            factura.ReferenciaFactus = factura.FacturaElectronicaSolicitada ? factura.NumeroFactura : null;
        }
        await facturas.PersistirAsync(factura, default);
    }

    private async Task<int?> FacturaDeOperacionAsync(CrearFacturaDto dto) =>
        VendeProductos(dto) ? await Ventas.FacturaDeOperacionAsync(dto.Operacion, default)
        : cobros is null ? null : await cobros.FacturaDeOperacionAsync(dto.Operacion, default);

    // El acuerdo de pago de una orden está en su crédito. Si ya venció, la factura lleva su propia fecha.
    private async Task UsarVencimientoDeOrdenAsync(CrearFacturaDto dto)
    {
        if (dto.IdOrdenServicio is int idOrden && vinculos is not null
            && await vinculos.VencimientoAsync(idOrden, default) is DateTime vence && vence.Date >= dto.FechaFactura.Date)
            dto.FechaVencimiento = vence.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // Una venta directa con saldo es un crédito, y todo crédito tiene vencimiento. El de una orden se autoriza en la orden.
    private static void ExigirVencimiento(Factura factura, decimal abono)
    {
        if (factura.IdOrdenServicio is null && factura.Total > abono && factura.FechaVencimiento is null)
            throw new ArgumentException($"Queda un saldo de {(factura.Total - abono).Pesos()}. Indica hasta cuándo puede pagarlo el cliente.");
    }

    // También las anteriores cuyo abono inicial solo bajó el saldo: ese dinero se recibió.
    private static bool TieneCobros(Factura factura) =>
        factura.PagosCartera.Count > 0 || factura.SaldoPendiente != factura.Total;

    private static bool EsProducto(CrearFacturaDetalleDto detalle) => detalle.Tipo.ToUpperInvariant() == "PRODUCTO";

    private static bool VendeProductos(CrearFacturaDto dto) => dto.Detalles.Any(EsProducto);

    private const string GarantiaDefinida = "La garantía de esta factura ya está definida, o ya se entregó.";
    private const string GarantiaIniciada = "La garantía de esta factura ya empezó con la entrega de la orden. Anúlala y registra otra.";

    private static bool TieneGarantias(Factura factura) => Garantias(factura).Any();

    private static bool TieneUnidades(Factura factura) => factura.Detalles.Any(d => d.IdLoteProducto.HasValue);

    private static bool PorEntregar(Factura factura) => factura.Estado != EstadoFacturaEnum.ANULADA
        && factura.Detalles.Any(d => d.LoteProducto?.Estado == EstadoLoteProductoEnum.RESERVADO);

    // Una posición por unidad, en el mismo orden en que AplicarDetalles crea las líneas.
    private static List<int?> Elegidas(CrearFacturaDto dto) => dto.Detalles.Where(EsProducto)
        .SelectMany(d => d.Unidades.Select(u => (int?)u).Concat(Enumerable.Repeat((int?)null, d.Cantidad - d.Unidades.Count))).ToList();

    // Las unidades iguales van juntas: así se calcula el impuesto y así las recibe Factus, en un solo ítem con su cantidad.
    private static void AgruparProductos(CrearFacturaDto dto)
    {
        var agrupadas = new List<CrearFacturaDetalleDto>();
        foreach (var detalle in dto.Detalles)
        {
            var igual = EsProducto(detalle) ? agrupadas.Find(a => EsProducto(a) && Referencia(a) == Referencia(detalle)) : null;
            if (igual is null) { agrupadas.Add(detalle); continue; }
            igual.Cantidad += detalle.Cantidad;
            igual.Unidades = [.. igual.Unidades, .. detalle.Unidades];
        }
        dto.Detalles = agrupadas;
    }

    private static (int?, decimal, decimal?, string?, string?, string?, int?) Referencia(CrearFacturaDetalleDto d) =>
        (d.IdProducto, d.PrecioUnitario, d.TarifaImpuesto, d.CodigoImpuesto, d.CodigoUnidadMedida, d.CodigoEstandar, d.GarantiaDias);

    private Task GuardarSinOrdenAsync(Factura factura, Func<Task> guardar) =>
        vinculos is null
            ? guardar()
            : vinculos.GuardarSinOrdenAsync(Leida(factura), guardar, default);

    private static FacturaLeidaDto Leida(Factura factura) =>
        new(factura.IdFactura, factura.IdCliente, factura.PagosCartera.Count, Garantias(factura).Count(),
            factura.Total, factura.Detalles.Any(d => d.Tipo == "PRODUCTO"));

    private static IEnumerable<GarantiaCliente> Garantias(Factura factura) => factura.Detalles.SelectMany(d => d.GarantiasCliente);

    private Task RetirarDeOrdenAsync(Factura factura, string usuario, string nota, Func<Task> guardar) =>
        factura.IdOrdenServicio is int idOrden
            ? Vinculos.RetirarAsync(idOrden, Leida(factura), nota, usuario, guardar, default)
            : GuardarSinOrdenAsync(factura, guardar);

    private async Task EnviarAFactusAsync(Factura factura, JsonElement solicitud, CancellationToken cancellationToken)
    {
        factura.ReferenciaFactus = factura.NumeroFactura;
        factura.FacturaElectronicaSolicitada = true;
        factura.EstadoFacturaFactus = "PENDIENTE";
        factura.SolicitudFactusJson = solicitud.GetRawText();
        await facturas.PersistirAsync(factura, cancellationToken);
        var respuesta = await factus.CrearYValidarAsync(solicitud, cancellationToken);
        if (respuesta.CodigoHttp == 409)
        {
            var eliminacion = await factus.EliminarNoValidadaAsync(factura.ReferenciaFactus, cancellationToken);
            if (eliminacion.CodigoHttp is >= 200 and < 300)
                respuesta = await factus.CrearYValidarAsync(solicitud, cancellationToken);
        }
        AplicarRespuestaFactus(factura, respuesta);
        await facturas.PersistirAsync(factura, cancellationToken);
    }

    private static JsonElement CrearSolicitudFactus(Factura factura, CrearFacturaDto dto, Cliente clienteFactura)
    {
        var referencia = factura.NumeroFactura;
        var pago = new
        {
            payment_form = dto.FormaPagoFactus,
            payment_method_code = dto.MetodoPagoFactus,
            amount = factura.Total.ToString("0.00", CultureInfo.InvariantCulture),
            due_date = dto.FormaPagoFactus == "2" ? dto.FechaVencimiento : null
        };
        var cliente = new
        {
            identification_document_code = dto.CodigoDocumentoCliente,
            identification = clienteFactura.NumDoc,
            company = dto.CodigoOrganizacionLegal == "1" ? dto.RazonSocialCliente ?? clienteFactura.Nombre : null,
            names = dto.CodigoOrganizacionLegal == "2"
                ? $"{dto.NombresCliente ?? clienteFactura.Nombre} {dto.ApellidosCliente}".Trim() : null,
            address = clienteFactura.Direccion ?? "",
            email = clienteFactura.Email ?? "",
            phone = clienteFactura.Telefono,
            legal_organization_code = dto.CodigoOrganizacionLegal,
            tribute_code = dto.CodigoTributoCliente.Trim().ToUpperInvariant(),
            country_code = "CO",
            responsibilities = new[] { dto.ResponsabilidadesCliente },
            municipality_code = dto.CodigoMunicipioCliente.Trim()
        };
        var items = dto.Detalles.Select((detalle, indice) => new
        {
            code_reference = detalle.IdProducto?.ToString(CultureInfo.InvariantCulture) ?? $"SERV-{indice + 1:D3}",
            name = detalle.Descripcion,
            quantity = detalle.Cantidad.ToString("0.00", CultureInfo.InvariantCulture),
            price = detalle.PrecioUnitario.ToString("0.00", CultureInfo.InvariantCulture),
            unit_measure_code = detalle.CodigoUnidadMedida,
            standard_code = detalle.CodigoEstandar,
            taxes = new[] { new { code = detalle.CodigoImpuesto, rate = (detalle.TarifaImpuesto ?? 0).ToString("0.00", CultureInfo.InvariantCulture) } }
        });
        return JsonSerializer.SerializeToElement(new
        {
            reference_code = referencia, document = "01", operation_type = "10", send_email = true,
            payment_details = new[] { pago }, customer = cliente, items
        });
    }

    private static void AplicarRespuestaFactus(Factura factura, DTOs.Factura.RespuestaFactusDto respuesta)
    {
        factura.RespuestaFactus = respuesta.Contenido.ValueKind == JsonValueKind.Undefined
            ? $"HTTP {respuesta.CodigoHttp}"
            : respuesta.Contenido.GetRawText();
        if (respuesta.CodigoHttp is < 200 or >= 300)
        {
            factura.EstadoFacturaFactus = $"ERROR_{respuesta.CodigoHttp}";
            return;
        }
        if (!respuesta.Contenido.TryGetProperty("data", out var data)) return;
        if (data.TryGetProperty("number", out var numero)) factura.NumeroFacturaFactus = numero.GetString();
        if (data.TryGetProperty("cufe", out var cufe)) factura.CufeFactus = cufe.GetString();
        factura.EstadoFacturaFactus = data.TryGetProperty("is_validated", out var validada) &&
            validada.ValueKind == JsonValueKind.True ? "VALIDADA" : "PENDIENTE";
    }

    private async Task<Factura> ObtenerEditableAsync(int id) =>
        await facturas.GetConDetallesAsync(id) ?? throw new KeyNotFoundException("Factura no encontrada.");

    private static bool EsValidada(Factura factura) =>
        string.Equals(factura.EstadoFacturaFactus, "VALIDADA", StringComparison.OrdinalIgnoreCase);

    private static Factura ConstruirFactura(CrearFacturaDto dto, string usuario, MetodoPagoEnum? anterior = null)
    {
        var factura = new Factura
        {
            IdCliente = dto.IdCliente, IdOrdenServicio = dto.IdOrdenServicio, IdUsuario = usuario,
            MetodoPago = MetodoLocal(dto.MetodoPago, anterior),
            FechaFactura = dto.FechaFactura.Date,
            Observaciones = dto.Observaciones, GarantiaDias = dto.GarantiaDias,
            FacturaElectronicaSolicitada = dto.FacturaElectronica
        };
        AplicarDetalles(factura, dto);
        return factura;
    }

    private static void AplicarCambios(Factura factura, CrearFacturaDto dto, string usuario)
    {
        factura.IdCliente = dto.IdCliente;
        factura.IdOrdenServicio = dto.IdOrdenServicio;
        factura.MetodoPago = MetodoLocal(dto.MetodoPago, factura.MetodoPago);
        factura.Observaciones = dto.Observaciones;
        // Con orden, el plazo del servicio está en ella. Se conserva el de las facturas anteriores.
        if (dto.IdOrdenServicio is null) factura.GarantiaDias = dto.GarantiaDias;
        factura.FechaFactura = dto.FechaFactura.Date;
        factura.FacturaElectronicaSolicitada = dto.FacturaElectronica;
        factura.Detalles.Clear();
        AplicarDetalles(factura, dto);
    }

    private static void AplicarDetalles(Factura factura, CrearFacturaDto dto)
    {
        var subtotal = 0m;
        var impuestos = 0m;
        foreach (var detalle in dto.Detalles)
        {
            var tipo = detalle.Tipo.Trim().ToUpperInvariant();
            var linea = detalle.Cantidad * detalle.PrecioUnitario;
            subtotal += linea;
            impuestos += dto.FacturaElectronica
                ? Math.Round(linea * (detalle.TarifaImpuesto ?? 0) / 100m, 2)
                : 0m;
            // Un producto ocupa una línea por unidad, para que cada una tenga su serial y su garantía.
            var lineas = EsProducto(detalle) ? detalle.Cantidad : 1;
            for (var i = 0; i < lineas; i++)
                factura.Detalles.Add(new FacturaDetalle
                {
                    Tipo = tipo, IdProducto = detalle.IdProducto,
                    Descripcion = detalle.Descripcion.Trim(), Cantidad = detalle.Cantidad / lineas,
                    PrecioUnitario = detalle.PrecioUnitario, TarifaImpuesto = detalle.TarifaImpuesto ?? 0,
                    GarantiaDias = detalle.GarantiaDias
                });
        }
        factura.Subtotal = subtotal;
        factura.Iva = dto.FacturaElectronica && subtotal > 0
            ? Math.Round(impuestos * 100m / subtotal, 2)
            : 0m;
        factura.Total = subtotal + impuestos;
        // Lo recibido lo descuenta su pago, al guardar.
        factura.SaldoPendiente = factura.Total;
        factura.Estado = factura.SaldoPendiente == 0 ? EstadoFacturaEnum.PAGADA : EstadoFacturaEnum.PENDIENTE;
        // Sin saldo no hay nada por vencer.
        factura.FechaVencimiento = factura.SaldoPendiente > 0 ? Vencimiento(dto) : null;
    }

    // Una factura anterior puede conservar TARJETA. Las nuevas dicen si fue débito o crédito.
    private static MetodoPagoEnum MetodoLocal(string metodo, MetodoPagoEnum? anterior = null) =>
        Enum.TryParse<MetodoPagoEnum>(metodo, true, out var resultado) && (ReglasPago.Metodos.Contains(resultado) || resultado == anterior)
            ? resultado : throw new ArgumentException("Selecciona un método de pago local válido.");

    private async Task ValidarInventarioAsync(CrearFacturaDto dto, CancellationToken cancellationToken)
    {
        var cantidadPorProducto = new Dictionary<int, int>();
        var cantidadPorLote = new Dictionary<int, int>();

        foreach (var detalle in dto.Detalles)
        {
            var tipo = ValidarTipoDetalle(detalle);
            if (tipo == "SERVICIO" || detalle.IdProducto is null or <= 0)
            {
                if (detalle.IdLoteProducto is not null)
                    throw new ArgumentException("Selecciona un producto para usar un lote.");
                continue;
            }

            var idProducto = detalle.IdProducto.Value;
            cantidadPorProducto[idProducto] = cantidadPorProducto.GetValueOrDefault(idProducto) + detalle.Cantidad;

            if (detalle.IdLoteProducto is int idLote)
                cantidadPorLote[idLote] = cantidadPorLote.GetValueOrDefault(idLote) + detalle.Cantidad;
        }

        await ValidarStockProductosAsync(dto.Detalles, cantidadPorProducto, cantidadPorLote, cancellationToken);
    }

    private static string ValidarTipoDetalle(CrearFacturaDetalleDto detalle)
    {
        var tipo = detalle.Tipo?.Trim().ToUpperInvariant();
        if (tipo is not ("PRODUCTO" or "SERVICIO"))
            throw new ArgumentException("Cada detalle debe indicar el tipo PRODUCTO o SERVICIO.");
        if (tipo == "SERVICIO" && (detalle.IdProducto is not null || detalle.IdLoteProducto is not null))
            throw new ArgumentException("Un detalle de tipo SERVICIO no debe tener un producto o lote asociado.");
        return tipo;
    }

    private async Task ValidarStockProductosAsync(
        List<CrearFacturaDetalleDto> detalles,
        Dictionary<int, int> cantidadPorProducto,
        Dictionary<int, int> cantidadPorLote,
        CancellationToken cancellationToken)
    {
        foreach (var (idProducto, totalSolicitado) in cantidadPorProducto)
        {
            var producto = await facturas.GetProductoActivoAsync(idProducto, cancellationToken)
                ?? throw new ArgumentException("El producto seleccionado no existe o está inactivo.");

            var lotesDelProducto = detalles
                .Where(d => d.IdProducto == idProducto && d.IdLoteProducto.HasValue)
                .Select(d => d.IdLoteProducto!.Value)
                .Distinct();

            var cantidadEnLotes = 0;
            foreach (var idLote in lotesDelProducto)
            {
                var lote = await facturas.GetLoteAsync(idLote, cancellationToken)
                    ?? throw new ArgumentException("El lote seleccionado no existe.");
                if (lote.IdProducto != producto.IdProducto)
                    throw new ArgumentException("El lote seleccionado no pertenece al producto.");
                if (lote.CantidadDisponible < cantidadPorLote[idLote])
                    throw new ArgumentException($"El lote no tiene stock suficiente de {producto.Nombre}.");
                cantidadEnLotes += cantidadPorLote[idLote];
            }

            var cantidadSinLote = totalSolicitado - cantidadEnLotes;
            if (cantidadSinLote > 0 && producto.StockActual - producto.StockReservado < cantidadSinLote)
                throw new ArgumentException($"No hay stock suficiente de {producto.Nombre}.");
        }
    }

    private static void Validar(CrearFacturaDto dto, string usuario)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (string.IsNullOrWhiteSpace(usuario)) throw new ArgumentException("Usuario no válido.");
        if (dto.IdCliente <= 0 || dto.Detalles.Count == 0)
            throw new ArgumentException("Selecciona cliente y detalles.");
        if (dto.FechaFactura == default || dto.FechaFactura.Date > DateTime.Today)
            throw new ArgumentException("La fecha de factura debe ser válida y no puede estar en el futuro.");
        if (dto.Detalles.Any(d => d.Cantidad <= 0 || d.PrecioUnitario < 0 ||
            d.TarifaImpuesto is < 0 or > 100 || string.IsNullOrWhiteSpace(d.Descripcion)))
            throw new ArgumentException("Verifica la descripción, cantidad, precio e IVA de cada detalle. El IVA debe estar entre 0 y 100.");
        foreach (var detalle in dto.Detalles) ValidarTipo(detalle);
        if (dto.Detalles.Where(EsProducto).GroupBy(d => d.IdProducto)
            .Any(g => g.Sum(d => (long)d.Cantidad) > Inventario.EscritorInventario.MaximoPorLinea))
            throw new ArgumentException($"Cada producto admite máximo {Inventario.EscritorInventario.MaximoPorLinea} unidades por factura.");
        // La base guarda dos decimales: un 0,001 pasaría como mayor que cero y quedaría en cero.
        if (dto.Detalles.Any(d => !ImporteAttribute.EsImporte(d.PrecioUnitario)) || decimal.Round(dto.AbonoInicial, 2) != dto.AbonoInicial)
            throw new ArgumentException("Los precios y el abono admiten máximo dos decimales.");
        if (dto.AbonoInicial < 0) throw new ArgumentException("El abono inicial no puede ser negativo.");
        if (Vencimiento(dto) is null && dto is { FacturaElectronica: true, FormaPagoFactus: "2" }) throw new ArgumentException(VencimientoInvalido);
        var total = dto.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario) +
            (dto.FacturaElectronica
                ? dto.Detalles.Sum(d => Math.Round(d.Cantidad * d.PrecioUnitario * (d.TarifaImpuesto ?? 0m) / 100m, 2))
                : 0m);
        if (dto.AbonoInicial > total)
            throw new ArgumentException("El abono inicial no puede superar el total de la factura.");
        if (!dto.FacturaElectronica) return;
        if (dto.Detalles.Any(d => d.TarifaImpuesto is null))
            throw new ArgumentException("Elige el IVA de cada línea de la factura electrónica.");
        if (string.IsNullOrWhiteSpace(dto.CodigoMunicipioCliente) ||
            dto.Detalles.Any(d => string.IsNullOrWhiteSpace(d.CodigoUnidadMedida) ||
                string.IsNullOrWhiteSpace(d.CodigoEstandar) || string.IsNullOrWhiteSpace(d.CodigoImpuesto)))
            throw new ArgumentException("Completa los códigos fiscales requeridos por Factus.");
        if (dto.CodigoTributoCliente.Trim().ToUpperInvariant() is not ("ZZ" or "01"))
            throw new ArgumentException("El código de tributo debe ser ZZ (no aplica) o 01 (IVA).");
        if (!System.Text.RegularExpressions.Regex.IsMatch(dto.CodigoMunicipioCliente.Trim(), @"^\d{5}$"))
            throw new ArgumentException("El código de municipio debe ser un código DIVIPOLA válido de 5 dígitos.");
    }

    private const string VencimientoInvalido = "La fecha de vencimiento del crédito debe ser válida y no anterior a la fecha de factura.";

    private static DateTime? Vencimiento(CrearFacturaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FechaVencimiento)) return null;
        return DateOnly.TryParse(dto.FechaVencimiento, out var fecha) && fecha >= DateOnly.FromDateTime(dto.FechaFactura)
            ? fecha.ToDateTime(TimeOnly.MinValue)
            : throw new ArgumentException(VencimientoInvalido);
    }

    // Cada producto lleva su plazo: el de la línea, el del catálogo o el sugerido para su condición.
    // El servicio de una orden usa el de la orden. Solo una venta directa lo toma de la factura.
    private async Task CompletarPlazosAsync(CrearFacturaDto dto)
    {
        if (dto.IdOrdenServicio is null && dto.Detalles.Any(d => !EsProducto(d))) plazos.Exigir(dto.GarantiaDias, null);
        else dto.GarantiaDias = 0;
        foreach (var servicio in dto.Detalles.Where(d => !EsProducto(d))) servicio.GarantiaDias = null;
        if (!VendeProductos(dto)) return;
        var productos = (await facturas.PlazosAsync(dto.Detalles.Where(EsProducto).Select(d => d.IdProducto!.Value).Distinct().ToList(), default))
            .ToDictionary(p => p.IdProducto);
        foreach (var detalle in dto.Detalles.Where(EsProducto))
        {
            if (!productos.TryGetValue(detalle.IdProducto!.Value, out var producto)) throw new ArgumentException("Elige un producto del catálogo.");
            if (detalle.GarantiaDias is int dias) plazos.Exigir(dias, producto.Condicion);
            else detalle.GarantiaDias = plazos.Predeterminado(producto.Condicion, producto.GarantiaDias);
        }
    }

    private static void ValidarTipo(CrearFacturaDetalleDto detalle)
    {
        if (!EsProducto(detalle))
        {
            if (detalle.Tipo.ToUpperInvariant() != "SERVICIO") throw new ArgumentException("Cada línea debe ser Producto o Servicio.");
            // Cobrar un producto como servicio lo sacaría del local sin descontarlo.
            if (detalle.IdProducto.HasValue) throw new ArgumentException("Si eliges un producto, la línea debe ser de tipo Producto.");
            return;
        }
        if (detalle.IdProducto is null or <= 0)
            throw new ArgumentException("Elige el producto del catálogo en cada línea de tipo Producto. Lo que no esté en el catálogo va como Servicio.");
        if (detalle.PrecioUnitario <= 0)
            throw new ArgumentException("El precio de cada producto debe ser mayor que cero.");
        if (detalle.Unidades.Count > detalle.Cantidad || detalle.Unidades.Distinct().Count() != detalle.Unidades.Count)
            throw new ArgumentException("Elegiste más unidades que la cantidad, o alguna repetida.");
    }

    // Las unidades iguales se muestran como una línea con sus seriales.
    private static List<CrearFacturaDetalleDto> Lineas(Factura factura) =>
        factura.Detalles.GroupBy(d => d.IdLoteProducto.HasValue
            ? (object)(d.IdProducto, d.Descripcion, d.PrecioUnitario, d.TarifaImpuesto, d.GarantiaDias) : d)
        .Select(g =>
        {
            var d = g.First();
            var cantidad = g.Sum(x => x.Cantidad);
            return new CrearFacturaDetalleDto
            {
                Tipo = d.Tipo, IdProducto = d.IdProducto, Descripcion = d.Descripcion, Cantidad = cantidad,
                PrecioUnitario = d.PrecioUnitario, TarifaImpuesto = d.TarifaImpuesto, GarantiaDias = d.GarantiaDias,
                ValorImpuesto = Math.Round(cantidad * d.PrecioUnitario * d.TarifaImpuesto / 100m, 2),
                Seriales = g.Where(x => x.LoteProducto?.Serial is not null).Select(x => x.LoteProducto!.Serial!).ToList()
            };
        }).ToList();

    private static FacturaDto Mapear(Factura factura) => new()
    {
        TieneUnidades = TieneUnidades(factura), TieneGarantias = TieneGarantias(factura), FaltaGarantia = FaltaGarantia(factura),
        PorEntregar = PorEntregar(factura),
        EsperaValidacion = factura.FacturaElectronicaSolicitada && !EsValidada(factura),
        IdFactura = factura.IdFactura, NumeroFactura = factura.NumeroFactura, GarantiaDias = factura.GarantiaDias,
        GarantiaDiasOrden = factura.OrdenServicio?.GarantiaDias,
        FechaVencimiento = factura.OrdenServicio?.FechaVencimientoCredito ?? factura.FechaVencimiento,
        TienePagos = TieneCobros(factura), AbonoSinRegistro = factura.Total - factura.SaldoPendiente - factura.PagosCartera.Sum(p => p.Abono),
        AdmiteEdicion = factura.Estado == EstadoFacturaEnum.PENDIENTE && !TieneCobros(factura) && !EsValidada(factura)
            && !TieneUnidades(factura) && !TieneGarantias(factura),
        Cliente = factura.Cliente?.Nombre ?? "", IdCliente = factura.IdCliente,
        OrdenServicio = factura.IdOrdenServicio?.ToString(), IdOrdenServicio = factura.IdOrdenServicio,
        CodigoOrden = factura.OrdenServicio?.Codigo, Subtotal = factura.Subtotal,
        Iva = factura.Iva, Total = factura.Total, SaldoPendiente = factura.SaldoPendiente,
        ValorIva = factura.FacturaElectronicaSolicitada
            ? Lineas(factura).Sum(d => d.ValorImpuesto)
            : 0m,
        MetodoPago = factura.MetodoPago.ToString(), Estado = factura.Estado.ToString(),
        FechaFactura = factura.FechaFactura, Observaciones = factura.Observaciones,
        FacturaElectronicaEstado = factura.EstadoFacturaFactus,
        NumeroFacturaFactus = factura.NumeroFacturaFactus, CufeFactus = factura.CufeFactus,
        RespuestaFactus = factura.RespuestaFactus,
        Detalles = Lineas(factura)
    };
}
