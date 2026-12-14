using System.Text.Json;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Factura;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Cartera;

// Lo común a todo pago: el de una factura, el de una orden y el que se recibe al facturar.
public static class ReglasPago
{
    public const string Modulo = "Cartera";
    public const string Tabla = "PagosCartera";

    // TARJETA solo queda en facturas anteriores: no dice si fue débito o crédito.
    public static readonly IReadOnlyList<MetodoPagoEnum> Metodos =
        [MetodoPagoEnum.EFECTIVO, MetodoPagoEnum.TRANSFERENCIA, MetodoPagoEnum.TARJETA_DEBITO, MetodoPagoEnum.TARJETA_CREDITO, MetodoPagoEnum.OTRO];

    public static string Texto(string metodo) => metodo switch
    {
        nameof(MetodoPagoEnum.EFECTIVO) => "Efectivo",
        nameof(MetodoPagoEnum.TRANSFERENCIA) => "Transferencia",
        nameof(MetodoPagoEnum.TARJETA) => "Tarjeta",
        nameof(MetodoPagoEnum.TARJETA_DEBITO) => "Tarjeta débito",
        nameof(MetodoPagoEnum.TARJETA_CREDITO) => "Tarjeta crédito",
        nameof(MetodoPagoEnum.OTRO) => "Otro",
        _ => metodo
    };

    internal static MetodoPagoEnum Validar(RegistrarPagoDto dto, string idUsuario)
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

    internal static void ValidarFecha(DateTime fecha, DateTime desde, DateTime ahora)
    {
        if (fecha.Date > ahora.Date || fecha.Date < desde.Date)
            throw new ArgumentException($"La fecha del pago debe estar entre el {desde:dd/MM/yyyy} y hoy.");
    }

    internal static PagoCartera Crear(RegistrarPagoDto dto, MetodoPagoEnum metodo, int idCliente, string usuario, DateTime ahora) => new()
    {
        IdCliente = idCliente, IdUsuario = usuario, Abono = dto.Abono, MetodoPago = metodo, CreatedAt = ahora,
        FechaPago = dto.Fecha.Date == ahora.Date ? ahora : dto.Fecha.Date,
        Referencia = Opcional(dto.Referencia), Observacion = Opcional(dto.Observacion)
    };

    internal static void Aplicar(Factura factura, PagoCartera pago)
    {
        if (pago.Abono > factura.SaldoPendiente)
            throw new InvalidOperationException($"El pago supera el saldo de {factura.SaldoPendiente.Pesos()}.");
        factura.PagosCartera.Add(pago);
        factura.SaldoPendiente -= pago.Abono;
        if (factura.SaldoPendiente == 0) factura.Estado = EstadoFacturaEnum.PAGADA;
    }

    // La copia del pago como se registró. Destino dice a qué factura u orden se aplicó.
    internal static Auditoria Registro(PagoCartera pago, string destino, decimal saldoAnterior, DateTime ahora) => new()
    {
        Tabla = Tabla, RegistroId = pago.IdPagoCartera, IdUsuario = pago.IdUsuario!, Modulo = Modulo,
        Accion = AccionAuditoriaEnum.INSERT, Observacion = "Registro de pago", CreatedAt = ahora,
        ValoresAnteriores = JsonSerializer.Serialize(new { Saldo = saldoAnterior }),
        ValoresNuevos = JsonSerializer.Serialize(new
        {
            Evento = "Pago", Detalle = $"Pago de {pago.Abono.Pesos()} a la {destino}.", pago.IdFactura, pago.IdOrdenServicio,
            pago.Abono, Metodo = pago.MetodoPago.ToString(), pago.Referencia, pago.Observacion, pago.FechaPago,
            Saldo = saldoAnterior - pago.Abono
        })
    };

    internal static string? Opcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
