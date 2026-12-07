using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Empresa;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador")]
[AutoValidateAntiforgeryToken]
public sealed class EmpresaController(IEmpresaService empresas) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var empresa = (await empresas.GetTodasAsync()).SingleOrDefault();
        return empresa is null ? View("SinConfigurar") : View(empresa);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var empresa = (await empresas.GetTodasAsync()).SingleOrDefault();
        return empresa is null ? RedirectToAction(nameof(Create)) : View(ToModelo(empresa));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(GuardarEmpresaDto modelo)
    {
        if (!ModelState.IsValid) return View(modelo);
        var empresa = (await empresas.GetTodasAsync()).SingleOrDefault();
        if (empresa is null) return RedirectToAction(nameof(Create));
        try
        {
            await empresas.ActualizarAsync(empresa.IdEmpresa, modelo);
            TempData["Success"] = "La información de la empresa fue actualizada.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            ModelState.AddModelError("", ex.Message);
            return View(modelo);
        }
    }

    [HttpGet]
    public IActionResult Create() => View("Formulario", new GuardarEmpresaDto());

    [HttpPost]
    public async Task<IActionResult> Create(GuardarEmpresaDto modelo)
    {
        if (!ModelState.IsValid) return View("Formulario", modelo);
        try
        {
            await empresas.CrearAsync(modelo);
            TempData["Success"] = "La información de la empresa fue registrada.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Formulario", modelo);
        }
    }

    private static GuardarEmpresaDto ToModelo(EmpresaDto empresa) => new()
    {
        Nombre = empresa.Nombre, Nit = empresa.Nit, Direccion = empresa.Direccion,
        Telefono = empresa.Telefono, Email = empresa.Email, Politicas = empresa.Politicas
    };
}
