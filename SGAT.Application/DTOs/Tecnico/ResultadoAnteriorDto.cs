using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Tecnico;

// Resultado técnico que tenía la orden antes de una reevaluación.
public sealed record ResultadoAnteriorDto(
    EstadoOrden Resultado, string Tecnico, string? Solucion, string Diagnostico, DateTime? FechaCierre,
    decimal CostoTotal, string? Detalle, DateTime FechaReevaluacion);
