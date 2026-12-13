using System.Text.Json;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public sealed class PagosFacturaService(
    IPagosFacturaRepository pagos, IVinculoOrdenFacturaRepository ordenes, ITransactionManager transacciones,
    IAppLockManager bloqueos, IFechaServidorService fechaServidor) : IPagosFacturaService
{
    private const string FacturaCambio = "El saldo de la factura cambió. Revisa los pagos registrados antes de continuar.";

    // La base no admite TARJETA en los pagos. Permitirla requiere una migración y definir RF-CAR-07.
    public static readonly IReadOnlyList<MetodoPagoEnum> Metodos =
        [MetodoPagoEnum.EFECTIVO, MetodoPagoEnum.TRANSFERENCIA, MetodoPagoEnum.OTRO];

    public Task<PagosFacturaDto?> ConsultarAsync(int idFactura, CancellationToken cancellationToken = default) =>
        pagos.ConsultarAsync(idFactura, cancellationToken);

    public async Task RegistrarAsync(
        RegistrarPagoDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        var metodo = Validar(dto, idUsuario);
        var vista = await pagos.ConsultarAsync(dto.IdFactura, cancellationToken)
            ?? throw new KeyNotFoundException("Factura no encontrada.");

        await using var transaccion = await transacciones.BeginTransactionAsync();
        if (vista.IdOrdenServicio is int orden) await bloqueos.TomarAsync(RegistroTaller.Bloqueo(orden));
        await bloqueos.TomarAsync(BloqueoOrden.Factura(dto.IdFactura));
        var factura = await CargarVigenteAsync(dto, vista.IdOrdenServicio, cancellationToken);
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        ValidarFecha(dto.Fecha, factura.FechaFactura, ahora);

        var pago = Aplicar(factura, dto, metodo, ahora);
        await pagos.GuardarAsync(cancellationToken);
        pagos.Agregar(Registro(factura, pago, dto.SaldoVisto, idUsuario, ahora));
        await pagos.GuardarAsync(cancellationToken);
        if (factura.IdOrdenServicio is int idOrden)
            await ordenes.AnotarAsync(idOrden, Nota(factura), idUsuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    private static MetodoPagoEnum Validar(RegistrarPagoDto dto, string idUsuario)
    {
        if (string.IsNullOrWhiteSpace(idUsuario)) throw new ArgumentException("Usuario no válido.");
        if (dto.Abono <= 0 || !ImporteAttribute.EsImporte(dto.Abono))
            throw new ArgumentException("El pago debe ser mayor que 0 y tener máximo dos decimales.");
        // Por nombre exacto: TryParse también acepta números, como "0".
        if (!Enum.TryParse<MetodoPagoEnum>(dto.Metodo, out var metodo) || !Metodos.Contains(metodo)
            || metodo.ToString() != dto.Metodo)
            throw new ArgumentException("Selecciona un medio de pago válido.");
        if (metodo == MetodoPagoEnum.TRANSFERENCIA && string.IsNullOrWhiteSpace(dto.Referencia))
            throw new ArgumentException("Escribe la referencia de la transferencia.");
        if (metodo == MetodoPagoEnum.OTRO && string.IsNullOrWhiteSpace(dto.Observacion))
            throw new ArgumentException("Explica en la observación cuál fue el medio de pago.");
        if (dto.Referencia?.Length > 100 || dto.Observacion?.Length > 255)
            throw new ArgumentException("La referencia admite 100 caracteres y la observación 255.");
        return metodo;
    }

    private static void ValidarFecha(DateTime fecha, DateTime fechaFactura, DateTime ahora)
    {
        if (fecha.Date > ahora.Date || fecha.Date < fechaFactura.Date)
            throw new ArgumentException("La fecha del pago debe estar entre la fecha de la factura y hoy.");
    }

    // Con los bloqueos tomados se vuelve a leer: un pago, una anulación o un vínculo pudo llegar antes.
    private async Task<Factura> CargarVigenteAsync(RegistrarPagoDto dto, int? idOrden, CancellationToken cancellationToken)
    {
        var factura = await pagos.CargarAsync(dto.IdFactura, cancellationToken)
            ?? throw new KeyNotFoundException("Factura no encontrada.");
        if (factura.Estado != EstadoFacturaEnum.PENDIENTE)
            throw new InvalidOperationException(factura.Estado == EstadoFacturaEnum.ANULADA
                ? "La factura está anulada y no admite pagos." : "La factura ya está pagada.");
        if (factura.SaldoPendiente != dto.SaldoVisto || factura.IdOrdenServicio != idOrden)
            throw new InvalidOperationException(FacturaCambio);
        return dto.Abono <= factura.SaldoPendiente
            ? factura
            : throw new InvalidOperationException($"El pago supera el saldo de {factura.SaldoPendiente.Pesos()}.");
    }

    private static PagoCartera Aplicar(Factura factura, RegistrarPagoDto dto, MetodoPagoEnum metodo, DateTime ahora)
    {
        var pago = new PagoCartera
        {
            IdFactura = factura.IdFactura, IdCliente = factura.IdCliente, IdOrdenServicio = factura.IdOrdenServicio,
            Abono = dto.Abono, MetodoPago = metodo, CreatedAt = ahora,
            FechaPago = dto.Fecha.Date == ahora.Date ? ahora : dto.Fecha.Date,
            Referencia = Opcional(dto.Referencia), Observacion = Opcional(dto.Observacion)
        };
        factura.PagosCartera.Add(pago);
        factura.SaldoPendiente -= dto.Abono;
        if (factura.SaldoPendiente == 0) factura.Estado = EstadoFacturaEnum.PAGADA;
        return pago;
    }

    private static string? Opcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    // El pago no tiene columna de responsable: quién lo registró queda aquí.
    private static Auditoria Registro(
        Factura factura, PagoCartera pago, decimal saldoAnterior, string usuario, DateTime ahora) => new()
    {
        Tabla = "PagosCartera", RegistroId = pago.IdPagoCartera, IdUsuario = usuario, Modulo = "Cartera",
        Accion = AccionAuditoriaEnum.INSERT, Observacion = "Registro de pago", CreatedAt = ahora,
        ValoresAnteriores = JsonSerializer.Serialize(new { Saldo = saldoAnterior, Estado = nameof(EstadoFacturaEnum.PENDIENTE) }),
        ValoresNuevos = JsonSerializer.Serialize(new
        {
            Evento = "Pago", Detalle = $"Pago de {pago.Abono.Pesos()} a la factura {factura.NumeroFactura}.",
            pago.IdFactura, pago.Abono, Metodo = pago.MetodoPago.ToString(), pago.Referencia, pago.Observacion, pago.FechaPago,
            Saldo = factura.SaldoPendiente, Estado = factura.Estado.ToString()
        })
    };

    // El historial de la orden lo ven también técnicos ajenos: va sin importes.
    private static string Nota(Factura factura) => factura.Estado == EstadoFacturaEnum.PAGADA
        ? $"Factura {factura.NumeroFactura} pagada."
        : $"Abono registrado en la factura {factura.NumeroFactura}.";
}
