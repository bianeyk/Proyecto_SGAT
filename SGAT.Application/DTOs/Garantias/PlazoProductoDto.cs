using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

// Lo que el catálogo dice de la garantía de un producto.
public sealed record PlazoProductoDto(int IdProducto, CondicionProductoEnum Condicion, int? GarantiaDias);
