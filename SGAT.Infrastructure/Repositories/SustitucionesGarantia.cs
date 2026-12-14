using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

internal static class SustitucionesGarantia
{
    public static Task<SustitucionGarantiaDto?> DeUnidadAsync(
        ApplicationDbContext context, int idLoteProducto, CancellationToken cancellationToken) =>
        Consultar(context).Where(s => s.IdUnidadOriginal == idLoteProducto)
            .OrderByDescending(s => s.IdGarantiaNueva).FirstOrDefaultAsync(cancellationToken);

    public static Task<SustitucionGarantiaDto?> DeSolicitudAsync(
        ApplicationDbContext context, int idSolicitud, CancellationToken cancellationToken) =>
        Consultar(context).Where(s => s.IdSolicitud == idSolicitud).SingleOrDefaultAsync(cancellationToken);

    // La cobertura nueva guarda la solicitud que la originó y la cobertura a la que sustituye.
    private static IQueryable<SustitucionGarantiaDto> Consultar(ApplicationDbContext context) =>
        context.GarantiasCliente.AsNoTracking()
            .Where(g => g.IdGarantiaClienteAnterior != null && g.IdSolicitudOrigen != null)
            .Select(g => new
            {
                Garantia = g, Unidad = g.GarantiaClienteAnterior!.IdLoteProducto
                    ?? (g.GarantiaClienteAnterior.IdGarantiaClienteAnterior == null
                        ? g.GarantiaClienteAnterior.FacturaDetalle!.IdLoteProducto : null)
            })
            .Select(x => new SustitucionGarantiaDto
            {
                IdGarantiaOriginal = x.Garantia.IdGarantiaClienteAnterior!.Value, IdGarantiaNueva = x.Garantia.IdGarantiaCliente,
                IdSolicitud = x.Garantia.IdSolicitudOrigen!.Value, Codigo = x.Garantia.SolicitudOrigen!.Codigo,
                IdUnidadOriginal = x.Unidad, IdUnidadNueva = x.Garantia.IdLoteProducto, SerialNueva = x.Garantia.LoteProducto!.Serial,
                Recibida = context.MovimientosInventario.Any(m => m.IdLoteProducto == x.Unidad
                    && m.Tipo == TipoMovimientoEnum.INGRESO_PROPIO
                    && m.Observacion == SustitucionGarantiaDto.MotivoRecepcion + x.Garantia.SolicitudOrigen!.Codigo)
            });
}
