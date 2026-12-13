using System.Security.Claims;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Validators;
using SGAT.Domain.Constants;

namespace SGAT.Web.Security;

public sealed class GarantiasContextoWeb(IHttpContextAccessor accessor) : IGarantiasContexto
{
    public string? IdGestor => IdConRol(RolesSistema.Administrador, RolesSistema.Gerente);

    public bool EsAdministrador => IdConRol(RolesSistema.Administrador) is not null;

    public string? IdTecnico => IdConRol(RolesSistema.Tecnico);

    private string? IdConRol(params string[] roles)
    {
        var usuario = accessor.HttpContext?.User;
        if (usuario?.Identity?.IsAuthenticated != true || !roles.Any(usuario.IsInRole))
            return null;
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        return IdentityIdValidator.EsValido(id) ? id : null;
    }
}
