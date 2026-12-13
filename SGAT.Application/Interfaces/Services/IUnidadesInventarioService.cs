using SGAT.Application.DTOs.Inventario;

namespace SGAT.Application.Interfaces.Services;

// Defectos, revisión, bajas, ajustes e ingresos sin compra de unidades propias.
public interface IUnidadesInventarioService
{
    Task<UnidadInventarioDetalleDto?> ObtenerAsync(int id, CancellationToken cancellationToken = default);
    Task CambiarAsync(CambiarUnidadDto dto, string idUsuario, CancellationToken cancellationToken = default);
    // Devuelve las unidades creadas.
    Task<IReadOnlyList<int>> IngresarAsync(IngresoPropioDto dto, string idUsuario, CancellationToken cancellationToken = default);
}
