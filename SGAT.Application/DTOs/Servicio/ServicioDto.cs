namespace SGAT.Application.DTOs.Servicio;

// El precio es una referencia: el cobro lo define el resultado de la orden.
public sealed record ServicioDto(int IdServicio, string Nombre, string? Descripcion, decimal? PrecioBase, int? GarantiaDias, bool Activo);

public sealed record GuardarServicioDto(string Nombre, string? Descripcion, decimal? PrecioBase, int? GarantiaDias, bool Activo);

// Un servicio registrado en una orden.
public sealed record ServicioOrdenDto(int Id, int IdServicio, string Nombre, string? Observacion, decimal? PrecioBase, int? GarantiaDias);

public sealed record AgregarServicioOrdenDto(int OrdenId, string Version, int IdServicio, string? Observacion);

public sealed record QuitarServicioOrdenDto(int OrdenId, string Version, int IdDetalle);
