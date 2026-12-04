using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.Domain.Constants;

namespace SGAT.Web.Controllers.Garantias;

[Authorize(Roles = RolesSistema.Administrador + "," + RolesSistema.Gerente)]
[AutoValidateAntiforgeryToken]
public abstract class GarantiasControllerBase(IGarantiasContexto contexto) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (contexto.IdGestor is null)
            context.Result = Forbid();
    }

    protected async Task<IActionResult> GuardarAsync(Func<Task<IActionResult>> accion, Func<IActionResult> volver)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Verifique los datos del formulario.";
            return volver();
        }
        try
        {
            var resultado = await accion();
            TempData["Success"] = "Operación registrada.";
            return resultado;
        }
        catch (GarantiaOperacionException error)
        {
            TempData["Error"] = error.Message;
            return volver();
        }
    }
}
