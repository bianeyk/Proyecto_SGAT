using System.Globalization;
using System.Text.Json;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public sealed class FacturaService(
    IFacturaRepository facturas, IFactusService factus, IVinculoOrdenFactura? vinculos = null) : IFacturaService
{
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

    public async Task<FacturaDto> CrearAsync(CrearFacturaDto dto, string idUsuarioCrea)
    {
        Validar(dto, idUsuarioCrea);
        await ExigirSinUnidadesAsync(dto);
        var cliente = await facturas.GetClienteActivoAsync(dto.IdCliente, default)
            ?? throw new ArgumentException("Selecciona un cliente válido.");
        var numero = await facturas.GenerarNumeroFacturaAsync();
        var factura = ConstruirFactura(dto, numero, idUsuarioCrea);
        await GuardarConOrdenAsync(factura, idUsuarioCrea, $"Factura {numero} registrada.");
        if (dto.FacturaElectronica)
            await EnviarAFactusAsync(factura, CrearSolicitudFactus(factura, dto, cliente), default);
        return Mapear(factura);
    }

    public async Task<FacturaDto> ActualizarAsync(int id, CrearFacturaDto dto, string idUsuario)
    {
        Validar(dto, idUsuario);
        var factura = await ObtenerEditableAsync(id);
        if (factura.ReferenciaFactus is not null && EsValidada(factura))
            throw new InvalidOperationException("Una factura validada por DIAN no se puede editar; corrígela con una nota crédito o débito.");

        // Editar rehace el saldo. Con pagos se perdería lo pagado, y una anulada volvería a estar vigente.
        if (factura.Estado != EstadoFacturaEnum.PENDIENTE || factura.PagosCartera.Count > 0)
            throw new InvalidOperationException("Solo se edita una factura pendiente y sin pagos. Anúlala y registra otra.");

        await ExigirSinUnidadesAsync(dto);
        // La orden se comprueba antes de tocar la factura electrónica pendiente.
        dto.IdOrdenServicio = ConservarOrden(factura, dto.IdOrdenServicio);
        if (dto.IdOrdenServicio is int idOrden)
            await Vinculos.ComprobarAsync(idOrden, dto.IdCliente, id, default);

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
        await GuardarConOrdenAsync(factura, idUsuario, $"Factura {factura.NumeroFactura} actualizada.");
        if (dto.FacturaElectronica)
            await EnviarAFactusAsync(factura, CrearSolicitudFactus(factura, dto, cliente), default);
        return Mapear(factura);
    }

    public async Task<FacturaDto> ReintentarFacturaElectronicaAsync(int id, CancellationToken cancellationToken)
    {
        var factura = await ObtenerEditableAsync(id);
        if (!factura.FacturaElectronicaSolicitada || string.IsNullOrWhiteSpace(factura.SolicitudFactusJson))
            throw new InvalidOperationException("La factura no tiene una solicitud electrónica pendiente para reintentar.");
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
        if (factura.PagosCartera.Count > 0)
            throw new InvalidOperationException("La factura tiene pagos registrados y no se puede anular.");
        if (factura.IdOrdenServicio is int idOrden) await Vinculos.ExigirAbiertaAsync(idOrden, default);
        if (factura.ReferenciaFactus is not null)
        {
            var respuesta = await factus.EliminarNoValidadaAsync(factura.ReferenciaFactus, default);
            if (respuesta.CodigoHttp is < 200 or >= 300)
                throw new InvalidOperationException("Factus rechazó la eliminación de la factura pendiente.");
        }
        factura.Estado = EstadoFacturaEnum.ANULADA;
        await RetirarDeOrdenAsync(factura, idUsuario, $"Factura {factura.NumeroFactura} anulada.",
            () => facturas.PersistirAsync(factura, default));
        return true;
    }

    public async Task<bool> EliminarAsync(int id, string idUsuario)
    {
        var factura = await ObtenerEditableAsync(id);
        if (EsValidada(factura))
            throw new InvalidOperationException("Una factura validada no se puede eliminar.");
        if (factura.PagosCartera.Count > 0)
            throw new InvalidOperationException("La factura tiene pagos registrados y no se puede eliminar.");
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
        factura.IdOrdenServicio = idOrden;
        foreach (var pago in factura.PagosCartera) pago.IdOrdenServicio = idOrden;
        await GuardarConOrdenAsync(factura, idUsuario, $"Factura {factura.NumeroFactura} vinculada a la orden.");
    }

    // Una factura vinculada no cambia de orden: se anula y se registra otra.
    private static int? ConservarOrden(Factura factura, int? solicitada) =>
        factura.IdOrdenServicio is null || solicitada is null || solicitada == factura.IdOrdenServicio
            ? factura.IdOrdenServicio ?? solicitada
            : throw new InvalidOperationException("La factura ya está vinculada a otra orden.");

    private Task GuardarConOrdenAsync(Factura factura, string usuario, string nota) =>
        factura.IdOrdenServicio is int idOrden
            ? Vinculos.GuardarAsync(idOrden, Leida(factura), nota, usuario,
                () => facturas.PersistirAsync(factura, default), default)
            : GuardarSinOrdenAsync(factura, () => facturas.PersistirAsync(factura, default));

    private Task GuardarSinOrdenAsync(Factura factura, Func<Task> guardar) =>
        vinculos is null || factura.IdFactura == 0
            ? guardar()
            : vinculos.GuardarSinOrdenAsync(Leida(factura), guardar, default);

    private static FacturaLeidaDto Leida(Factura factura) =>
        new(factura.IdFactura, factura.IdCliente, factura.PagosCartera.Count);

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
            taxes = new[] { new { code = detalle.CodigoImpuesto, rate = detalle.TarifaImpuesto.ToString("0.00", CultureInfo.InvariantCulture) } }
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

    // Vender una unidad sin descontarla permitiría venderla dos veces. Se habilita con la venta directa.
    private async Task ExigirSinUnidadesAsync(CrearFacturaDto dto)
    {
        var productos = dto.Detalles.Where(d => d.IdProducto.HasValue).Select(d => d.IdProducto!.Value).Distinct().ToList();
        if (productos.Count > 0 && await facturas.TienenUnidadesAsync(productos, default))
            throw new InvalidOperationException("Hay un producto con inventario por unidades. Su venta todavía no está disponible.");
    }

    private async Task<Factura> ObtenerEditableAsync(int id) =>
        await facturas.GetConDetallesAsync(id) ?? throw new KeyNotFoundException("Factura no encontrada.");

    private static bool EsValidada(Factura factura) =>
        string.Equals(factura.EstadoFacturaFactus, "VALIDADA", StringComparison.OrdinalIgnoreCase);

    private static Factura ConstruirFactura(CrearFacturaDto dto, string numero, string usuario)
    {
        var factura = new Factura
        {
            IdCliente = dto.IdCliente, IdOrdenServicio = dto.IdOrdenServicio, IdUsuario = usuario,
            NumeroFactura = numero, MetodoPago = MetodoLocal(dto.MetodoPago),
            FechaFactura = dto.FechaFactura.Date,
            Observaciones = dto.Observaciones, GarantiaDias = dto.GarantiaDias,
            FacturaElectronicaSolicitada = dto.FacturaElectronica,
            ReferenciaFactus = dto.FacturaElectronica ? numero : null
        };
        AplicarDetalles(factura, dto);
        return factura;
    }

    private static void AplicarCambios(Factura factura, CrearFacturaDto dto, string usuario)
    {
        factura.IdCliente = dto.IdCliente;
        factura.IdOrdenServicio = dto.IdOrdenServicio;
        factura.MetodoPago = MetodoLocal(dto.MetodoPago);
        factura.Observaciones = dto.Observaciones;
        factura.GarantiaDias = dto.GarantiaDias;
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
            var linea = detalle.Cantidad * detalle.PrecioUnitario;
            subtotal += linea;
            impuestos += dto.FacturaElectronica
                ? Math.Round(linea * detalle.TarifaImpuesto / 100m, 2)
                : 0m;
            factura.Detalles.Add(new FacturaDetalle
            {
                Tipo = detalle.Tipo.ToUpperInvariant(), IdProducto = detalle.IdProducto,
                Descripcion = detalle.Descripcion.Trim(), Cantidad = detalle.Cantidad,
                PrecioUnitario = detalle.PrecioUnitario, TarifaImpuesto = detalle.TarifaImpuesto
            });
        }
        factura.Subtotal = subtotal;
        factura.Iva = dto.FacturaElectronica && subtotal > 0
            ? Math.Round(impuestos * 100m / subtotal, 2)
            : 0m;
        factura.Total = subtotal + impuestos;
        factura.SaldoPendiente = factura.Total - Math.Clamp(dto.AbonoInicial, 0, factura.Total);
        factura.Estado = factura.SaldoPendiente == 0 ? EstadoFacturaEnum.PAGADA : EstadoFacturaEnum.PENDIENTE;
    }

    private static MetodoPagoEnum MetodoLocal(string metodo) =>
        Enum.TryParse<MetodoPagoEnum>(metodo, true, out var resultado) && Enum.IsDefined(resultado)
            ? resultado : throw new ArgumentException("Selecciona un método de pago local válido.");

    private static void Validar(CrearFacturaDto dto, string usuario)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (string.IsNullOrWhiteSpace(usuario)) throw new ArgumentException("Usuario no válido.");
        if (dto.IdCliente <= 0 || dto.Detalles.Count == 0 || dto.GarantiaDias < 0)
            throw new ArgumentException("Selecciona cliente, detalles y una garantía válida.");
        if (dto.FechaFactura == default || dto.FechaFactura.Date > DateTime.Today)
            throw new ArgumentException("La fecha de factura debe ser válida y no puede estar en el futuro.");
        if (dto.Detalles.Any(d => d.Cantidad <= 0 || d.PrecioUnitario < 0 ||
            d.TarifaImpuesto is < 0 or > 100 || string.IsNullOrWhiteSpace(d.Descripcion)))
            throw new ArgumentException("Verifica la descripción, cantidad, precio e IVA de cada detalle. El IVA debe estar entre 0 y 100.");
        if (dto.AbonoInicial < 0) throw new ArgumentException("El abono inicial no puede ser negativo.");
        if (!dto.FacturaElectronica) return;
        if (string.IsNullOrWhiteSpace(dto.CodigoMunicipioCliente) ||
            dto.Detalles.Any(d => string.IsNullOrWhiteSpace(d.CodigoUnidadMedida) ||
                string.IsNullOrWhiteSpace(d.CodigoEstandar) || string.IsNullOrWhiteSpace(d.CodigoImpuesto)))
            throw new ArgumentException("Completa los códigos fiscales requeridos por Factus.");
        if (dto.CodigoTributoCliente.Trim().ToUpperInvariant() is not ("ZZ" or "01"))
            throw new ArgumentException("El código de tributo debe ser ZZ (no aplica) o 01 (IVA).");
        if (!System.Text.RegularExpressions.Regex.IsMatch(dto.CodigoMunicipioCliente.Trim(), @"^\d{5}$"))
            throw new ArgumentException("El código de municipio debe ser un código DIVIPOLA válido de 5 dígitos.");
        if (dto.FormaPagoFactus == "2" &&
            (!DateOnly.TryParse(dto.FechaVencimiento, out var vencimiento) ||
             vencimiento < DateOnly.FromDateTime(dto.FechaFactura)))
            throw new ArgumentException("La fecha de vencimiento del crédito debe ser válida y no anterior a la fecha de factura.");
    }

    private static FacturaDto Mapear(Factura factura) => new()
    {
        IdFactura = factura.IdFactura, NumeroFactura = factura.NumeroFactura, GarantiaDias = factura.GarantiaDias,
        TienePagos = factura.PagosCartera.Count > 0,
        AdmiteEdicion = factura.Estado == EstadoFacturaEnum.PENDIENTE && factura.PagosCartera.Count == 0 && !EsValidada(factura),
        Cliente = factura.Cliente?.Nombre ?? "", IdCliente = factura.IdCliente,
        OrdenServicio = factura.IdOrdenServicio?.ToString(), IdOrdenServicio = factura.IdOrdenServicio,
        CodigoOrden = factura.OrdenServicio?.Codigo, Subtotal = factura.Subtotal,
        Iva = factura.Iva, Total = factura.Total, SaldoPendiente = factura.SaldoPendiente,
        ValorIva = factura.FacturaElectronicaSolicitada
            ? factura.Detalles.Sum(d => Math.Round(d.Cantidad * d.PrecioUnitario * d.TarifaImpuesto / 100m, 2))
            : 0m,
        MetodoPago = factura.MetodoPago.ToString(), Estado = factura.Estado.ToString(),
        FechaFactura = factura.FechaFactura, Observaciones = factura.Observaciones,
        FacturaElectronicaEstado = factura.EstadoFacturaFactus,
        NumeroFacturaFactus = factura.NumeroFacturaFactus, CufeFactus = factura.CufeFactus,
        RespuestaFactus = factura.RespuestaFactus,
        Detalles = factura.Detalles.Select(d => new CrearFacturaDetalleDto
        {
            Tipo = d.Tipo, IdProducto = d.IdProducto, Descripcion = d.Descripcion,
            Cantidad = d.Cantidad, PrecioUnitario = d.PrecioUnitario,
            TarifaImpuesto = d.TarifaImpuesto,
            ValorImpuesto = Math.Round(d.Cantidad * d.PrecioUnitario * d.TarifaImpuesto / 100m, 2)
        }).ToList()
    };
}
