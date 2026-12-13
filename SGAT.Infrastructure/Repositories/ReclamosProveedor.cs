using System.Linq.Expressions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

internal static class ReclamosProveedor
{
    public static readonly Expression<Func<GarantiaProveedor, bool>> Abierto = g =>
        g.Estado == EstadoGarantiaProveedorEnum.PENDIENTE_ENVIO || g.Estado == EstadoGarantiaProveedorEnum.ENVIADO
        || g.Estado == EstadoGarantiaProveedorEnum.EN_PROCESO;
}
