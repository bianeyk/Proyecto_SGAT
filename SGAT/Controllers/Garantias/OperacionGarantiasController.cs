using Microsoft.AspNetCore.Mvc;
using SGAT.Application.Services.Garantias;

namespace SGAT.Web.Controllers.Garantias;

[AutoValidateAntiforgeryToken]
public abstract class OperacionGarantiasController : Controller
{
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
