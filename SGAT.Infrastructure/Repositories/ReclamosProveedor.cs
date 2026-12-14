using System.Linq.Expressions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

internal static class ReclamosProveedor
{
    // Sin cerrar, o cerrado con la unidad enviada y sin destino: hasta entonces el reclamo decide qué pasa con ella.
    public static readonly Expression<Func<GarantiaProveedor, bool>> Abierto = g =>
        g.Estado == EstadoGarantiaProveedorEnum.PENDIENTE_ENVIO || g.Estado == EstadoGarantiaProveedorEnum.ENVIADO
        || g.Estado == EstadoGarantiaProveedorEnum.EN_PROCESO || (g.FechaEnvio != null && g.DestinoFisico == null);
}
