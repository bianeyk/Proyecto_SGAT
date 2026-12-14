namespace SGAT.Application.DTOs.Cartera;

// Valor es el saldo del día de la autorización. La deuda actual se calcula con los pagos.
public sealed record CreditoOrdenDto(
    decimal Valor, DateTime Vencimiento, DateTime Autorizado, string AutorizadoPor, string? Observaciones);

// SaldoVisto es lo que la persona tenía en pantalla: si cambió, el crédito no se autoriza.
public sealed record AutorizarCreditoDto(DateTime Vencimiento, string? Observaciones, decimal SaldoVisto);

public sealed record CambiarVencimientoDto(DateTime Vencimiento, string? Motivo, DateTime? VencimientoVisto);

// Autorización, retiro y cambios de fecha, con su responsable.
public sealed record EventoCarteraDto(DateTime Fecha, string Usuario, string Evento, string? Detalle);
