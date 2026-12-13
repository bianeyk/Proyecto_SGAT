namespace SGAT.Application.DTOs.Tecnico;

// Confirmación o cambio del costo al terminar una reevaluación.
public sealed record CambioCostoDto(string? Detalle, string Usuario, DateTime Fecha);
