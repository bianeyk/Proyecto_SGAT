using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Servicio;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;

namespace SGAT.Application.Services;

// Cambiar el catálogo no toca las órdenes terminadas: cada una guarda su descripción y el plazo general que se fijó.
public sealed class CatalogoServiciosService(IServicioRepository servicios, IPoliticaGarantia politica) : ICatalogoServiciosService
{
    private const int MaximoNombre = 100;
    private const int MaximoDescripcion = 255;
    private const decimal PrecioMaximo = 99_999_999.99m;

    public Task<PagedResult<ServicioDto>> BuscarAsync(string? termino, int pagina, CancellationToken cancellationToken) =>
        servicios.BuscarAsync(Texto(termino, MaximoNombre), Math.Clamp(pagina, 1, 1000), cancellationToken);

    public async Task<ServicioDto?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        await servicios.ObtenerAsync(id, cancellationToken) is { } s
            ? new(s.IdServicio, s.Nombre, s.DescripcionBase, s.PrecioBase, s.GarantiaDias, s.Activo == true)
            : null;

    public async Task GuardarAsync(int id, GuardarServicioDto dto, CancellationToken cancellationToken)
    {
        var nombre = Texto(dto.Nombre, MaximoNombre) ?? throw new ArgumentException("Escribe el nombre del servicio.");
        var descripcion = Texto(dto.Descripcion, MaximoDescripcion);
        if (dto.PrecioBase is decimal precio && (!ImporteAttribute.EsImporte(precio) || precio > PrecioMaximo))
            throw new ArgumentException("El precio debe estar entre 0 y 99.999.999,99, con máximo dos decimales.");
        if (dto.GarantiaDias is int dias) politica.Exigir(dias, null);
        var servicio = id == 0 ? new Servicio() : await ExigirAsync(id, cancellationToken);
        if (await servicios.NombreExisteAsync(nombre, id, cancellationToken))
            throw new ArgumentException("Ya existe un servicio con ese nombre.");
        servicio.Nombre = nombre;
        servicio.DescripcionBase = descripcion;
        servicio.PrecioBase = dto.PrecioBase;
        servicio.GarantiaDias = dto.GarantiaDias;
        servicio.Activo = dto.Activo;
        if (id == 0) servicios.Agregar(servicio);
        await servicios.GuardarAsync(cancellationToken);
    }

    public async Task CambiarEstadoAsync(int id, CancellationToken cancellationToken)
    {
        var servicio = await ExigirAsync(id, cancellationToken);
        servicio.Activo = servicio.Activo != true;
        await servicios.GuardarAsync(cancellationToken);
    }

    private async Task<Servicio> ExigirAsync(int id, CancellationToken cancellationToken) =>
        await servicios.ObtenerAsync(id, cancellationToken) ?? throw new KeyNotFoundException("Servicio no encontrado.");

    private static string? Texto(string? valor, int maximo)
    {
        var texto = TextNormalization.CollapseOptional(valor);
        return texto?.Length > maximo ? throw new ArgumentException($"El texto no puede superar {maximo} caracteres.") : texto;
    }
}
