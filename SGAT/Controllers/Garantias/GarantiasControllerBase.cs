using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;

namespace SGAT.Web.Controllers.Garantias;

[Authorize(Roles = RolesSistema.Administrador + "," + RolesSistema.Gerente)]
public abstract class GarantiasControllerBase(IGarantiasContexto contexto) : OperacionGarantiasController
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (contexto.IdGestor is null)
            context.Result = Forbid();
    }
}
