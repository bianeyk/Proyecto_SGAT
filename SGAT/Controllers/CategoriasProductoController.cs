using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Producto;
using SGAT.Application.Interfaces.Services;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.CategoriaProducto;

namespace SGAT.Web.Controllers
{
    [Authorize(Roles = "Administrador,Gerente")]
    public class CategoriasProductoController : Controller
    {
        private readonly ICategoriaProductoService _categoriaService;

        public CategoriasProductoController(ICategoriaProductoService categoriaService)
        {
            _categoriaService = categoriaService;
        }

        // GET: /CategoriasProducto
        [HttpGet]
        [EnableRateLimiting(RateLimitPolicies.Search)]
        public IActionResult Index(string? termino, int pagina = 1) =>
            RedirectToAction("Index", "Categorias", new { tipo = "producto", termino, pagina });

        // GET: /CategoriasProducto/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoriaProductoViewModel { Activo = true });
        }

        // POST: /CategoriasProducto/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoriaProductoViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            try
            {
                await _categoriaService.CrearAsync(new CategoriaProductoDto
                {
                    Nombre = vm.Nombre,
                    Descripcion = vm.Descripcion,
                    Activo = vm.Activo
                });

                TempData["Success"] = "Categoría creada correctamente.";
                return VolverAlCatalogo();
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(vm.Nombre), ex.Message);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }

            return View(vm);
        }

        // GET: /CategoriasProducto/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
                return NotFound();

            var categoria = await _categoriaService.GetByIdAsync(id);
            if (categoria is null)
                return NotFound();

            return View(new CategoriaProductoViewModel
            {
                IdCategoriaProducto = categoria.IdCategoriaProducto,
                Nombre = categoria.Nombre,
                Descripcion = categoria.Descripcion,
                Activo = categoria.Activo
            });
        }

        // POST: /CategoriasProducto/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CategoriaProductoViewModel vm)
        {
            if (id != vm.IdCategoriaProducto)
                return NotFound();

            if (!ModelState.IsValid)
                return View(vm);

            try
            {
                await _categoriaService.ActualizarAsync(id, new CategoriaProductoDto
                {
                    Nombre = vm.Nombre,
                    Descripcion = vm.Descripcion,
                    Activo = vm.Activo
                });

                TempData["Success"] = "Categoría actualizada correctamente.";
                return VolverAlCatalogo();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(vm.Nombre), ex.Message);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }

            return View(vm);
        }

        // POST: /CategoriasProducto/ActivarDesactivar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivarDesactivar(int id)
        {
            try
            {
                await _categoriaService.ActivarDesactivarAsync(id);
                TempData["Success"] = "Estado de la categoría actualizado correctamente.";
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }

            return VolverAlCatalogo();
        }

        private IActionResult VolverAlCatalogo() => RedirectToAction("Index", "Categorias", new { tipo = "producto" });
    }
}
