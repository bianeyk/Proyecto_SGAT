using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.OrdenServicio;

public sealed record EditarOrdenDto(
    string Prioridad, DateTime? FechaPrometida, string? Observaciones, string Version, string Usuario, bool EsGestor);

public sealed record HistorialOrdenDto(
    DateTime Fecha, string Estado, string Usuario, string? Comentario, EstadoOrden? Avance);

public sealed record FiltroOrdenDto(string? Termino = null, int? Estado = null, int Pagina = 1);

public sealed record OpcionOrdenDto(int Id, string Nombre);

public sealed record OpcionTecnicoDto(string Id, string Nombre);

public sealed record ReasignarTecnicoDto(string IdTecnico, string? Motivo, string Version);
