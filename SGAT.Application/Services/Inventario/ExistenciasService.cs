using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Application.Services.Inventario;

public sealed class ExistenciasService(
    IExistenciasRepository existencias, IFechaServidorService fechaServidor) : IExistenciasService
{
    public const int DiasAvisoGarantia = 30;

    public async Task<PagedResult<ExistenciaProductoDto>> ConsultarAsync(
        FiltroExistenciasDto filtro, CancellationToken cancellationToken)
    {
        var (hoy, limite) = await VentanaAsync(cancellationToken);
        var normalizado = filtro with
        {
            Termino = Texto(filtro.Termino), Pagina = PaginacionHelper.NormalizarPagina(filtro.Pagina)
        };
        return await existencias.ConsultarAsync(normalizado, hoy, limite, cancellationToken);
    }

    public async Task<ResumenExistenciasDto> ResumenAsync(CancellationToken cancellationToken)
    {
        var (hoy, limite) = await VentanaAsync(cancellationToken);
        return await existencias.ResumenAsync(hoy, limite, cancellationToken);
    }

    public async Task<ProductoExistenciasDto?> ProductoAsync(
        FiltroProductoExistenciasDto filtro, CancellationToken cancellationToken)
    {
        var (hoy, limite) = await VentanaAsync(cancellationToken);
        if (await existencias.ProductoAsync(filtro.IdProducto, hoy, limite, cancellationToken) is not { } producto) return null;
        var normalizado = filtro with
        {
            Serial = Texto(filtro.Serial), PaginaUnidades = PaginacionHelper.NormalizarPagina(filtro.PaginaUnidades),
            PaginaMovimientos = PaginacionHelper.NormalizarPagina(filtro.PaginaMovimientos)
        };
        return new(producto, await existencias.UnidadesAsync(normalizado, cancellationToken),
            await existencias.MovimientosAsync(normalizado, cancellationToken));
    }

    private async Task<(DateTime Hoy, DateTime Limite)> VentanaAsync(CancellationToken cancellationToken)
    {
        var hoy = (await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken)).Date;
        return (hoy, hoy.AddDays(DiasAvisoGarantia + 1));
    }

    private static string? Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
