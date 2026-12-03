using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Categorias;

namespace SGAT.Web.Controllers;

[Authorize(Roles = "Administrador,Gerente")]
public sealed class CategoriasController(ICategoriaProductoService productos, ICategoriaDispositivoService dispositivos) : Controller
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index(string tipo = "producto", string? termino = null, int pagina = 1)
    {
        pagina = Math.Clamp(pagina, 1, 10_000);
        termino = termino?.Trim();
        if (string.IsNullOrEmpty(termino)) termino = null;
        if (termino is { Length: < 2 or > 100 }) return BadRequest("La búsqueda debe tener entre 2 y 100 caracteres.");
        if (tipo == "producto")
        {
            var p = await productos.GetPageAsync(termino, pagina, 25);
            return View(new CatalogoCategoriasViewModel(tipo, termino, pagina, p.Items.Select(c =>
                new FilaCategoria(c.IdCategoriaProducto, c.Nombre, c.Descripcion, c.Activo)).ToList(),
                p.TotalCount, p.ActiveCount, p.InactiveCount));
        }
        if (tipo != "dispositivo") return BadRequest("Tipo de categoría inválido.");
        var d = await dispositivos.GetPageAsync(termino, pagina, 25);
        return View(new CatalogoCategoriasViewModel(tipo, termino, pagina, d.Items.Select(c =>
            new FilaCategoria(c.IdCategoriaDispositivo, c.Nombre, c.Descripcion, c.Activo)).ToList(),
            d.TotalCount, d.ActiveCount, d.InactiveCount));
    }
}
