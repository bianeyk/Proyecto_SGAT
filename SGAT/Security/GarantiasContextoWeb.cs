using System.Security.Claims;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Validators;
using SGAT.Domain.Constants;

namespace SGAT.Web.Security;

public sealed class GarantiasContextoWeb(IHttpContextAccessor accessor) : IGarantiasContexto
{
    public string? IdGestor
    {
        get
        {
            var usuario = accessor.HttpContext?.User;
            if (usuario?.Identity?.IsAuthenticated != true
                || !(usuario.IsInRole(RolesSistema.Administrador) || usuario.IsInRole(RolesSistema.Gerente)))
                return null;
            var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
            return IdentityIdValidator.EsValido(id) ? id : null;
        }
    }
}
