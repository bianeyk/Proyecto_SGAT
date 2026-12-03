using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.Constants;
using SGAT.Application.DTOs.Proveedor;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Proveedor;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SGAT.Web.Controllers
{
    [Authorize(Roles = RolesSistema.Administrador)]
    [AutoValidateAntiforgeryToken]

    public class ProveedoresController : Controller
    {
        private readonly IProveedorService _proveedorService;

        public ProveedoresController(IProveedorService proveedorService)
        {
            _proveedorService = proveedorService;
        }
        private const string ClaveMensajeExito = "Success";

        // GET: Proveedores
        [HttpGet]
        [EnableRateLimiting(RateLimitPolicies.Search)]
        public async Task<IActionResult> Index(
            [FromQuery] ProveedorFiltroViewModel filtro)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Los parámetros de búsqueda no son válidos. " +
                    "Verifique los filtros seleccionados.";

                return RedirectToAction(nameof(Index));
            }

            var filtroDto = new ProveedorFiltroDto
            {
                Termino = filtro.Termino,
                Activo = filtro.Activo,
                Pagina = filtro.Pagina,
                TamanoPagina = filtro.TamanoPagina
            };

            try
            {
                var resultado = await _proveedorService
                    .GetPageAsync(filtroDto);

                var vm = new ProveedorIndexViewModel
                {
                    Filtro = filtro,
                    Resultado = resultado
                };

                if (filtro.Pagina > vm.TotalPaginas)
                {
                    return RedirectToAction(nameof(Index), new
                    {
                        Termino = filtro.Termino,
                        Activo = filtro.Activo,
                        Pagina = vm.TotalPaginas,
                        TamanoPagina = filtro.TamanoPagina
                    });
                }

                return View(vm);
            }
            catch (ArgumentException)
            {
                TempData["Error"] =
                    "No fue posible realizar la búsqueda. " +
                    "Verifique los parámetros ingresados.";

                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Proveedores/Details/5
        [HttpGet]
        public async Task<IActionResult> Details([FromRoute] int id)
        {
            if (!EsIdValido(id))
            {
                return BadRequest("El identificador del proveedor no es válido.");
            }

            var proveedor = await _proveedorService.GetByIdAsync(id);

            if (proveedor is null)
            {
                return NotFound();
            }

            return View(proveedor);
        }
        // GET: Proveedores/Create
        [HttpGet]
        public IActionResult Create()
        {
            var vm = new ProveedorCreateViewModel();

            return View(vm);
        }

        // POST: Proveedores/Create
        [HttpPost]
        public async Task<IActionResult> Create([FromForm] ProveedorCreateViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var dto = new CrearProveedorDto
            {
                Nombre = vm.Nombre,
                Nit = vm.Nit,
                Contacto = vm.Contacto,
                Telefono = vm.Telefono,
                Email = vm.Email,
                Direccion = vm.Direccion
            };

            try
            {
                await _proveedorService.CrearAsync(dto);

                TempData[ClaveMensajeExito] = "El proveedor se registró correctamente.";

                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(string.Empty,
                    "Verifique que los datos del proveedor sean válidos.");
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError(string.Empty,
                    "No fue posible registrar el proveedor. " +
                    "Verifique que la identificación no esté registrada.");
            }

            return View(vm);
        }
        // GET: Proveedores/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            if (!EsIdValido(id))
            {
                return BadRequest(
                    "El identificador del proveedor no es válido.");
            }

            var proveedor = await _proveedorService.GetByIdAsync(id);

            if (proveedor is null)
            {
                return NotFound();
            }

            var vm = new ProveedorEditViewModel
            {
                IdProveedor = proveedor.IdProveedor,
                Nit = proveedor.Nit,
                Nombre = proveedor.Nombre,
                Contacto = proveedor.Contacto,
                Telefono = proveedor.Telefono,
                Email = proveedor.Email,
                Direccion = proveedor.Direccion
            };

            return View(vm);
        }
        // POST: Proveedores/Edit/5
        [HttpPost]
        public async Task<IActionResult> Edit([FromRoute] int id,[FromForm] ProveedorEditViewModel vm)
        {
            if (!EsIdValido(id))
            {
                return BadRequest(
                    "El identificador del proveedor no es válido.");
            }

            var proveedor = await _proveedorService
                .GetByIdAsync(id);

            if (proveedor is null)
            {
                return NotFound();
            }

            vm.IdProveedor = proveedor.IdProveedor;
            vm.Nit = proveedor.Nit;

            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var dto = new ActualizarProveedorDto
            {
                Nombre = vm.Nombre,
                Contacto = vm.Contacto,
                Telefono = vm.Telefono,
                Email = vm.Email,
                Direccion = vm.Direccion
            };

            try
            {
                await _proveedorService.ActualizarAsync(id, dto);

                TempData[ClaveMensajeExito] =
                    "El proveedor se actualizó correctamente.";

                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Verifique que los datos del proveedor sean válidos.");
            }

            return View(vm);
        }
        // POST: Proveedores/Inactivar/5
        [HttpPost]
        public Task<IActionResult> Inactivar([FromRoute] int id,[FromForm] ProveedorFiltroViewModel filtro)
        {
            return CambiarEstadoAsync(id, false, filtro);
        }

        /// POST: Proveedores/Activar/5
        [HttpPost]
        public Task<IActionResult> Activar([FromRoute] int id,[FromForm] ProveedorFiltroViewModel filtro)
        {
            return CambiarEstadoAsync(id, true, filtro);
        }

        private bool EsIdValido(int id)
        {
            if (id <= 0)
            {
                return false;
            }

            return !ModelState.TryGetValue(
                nameof(id), out var estadoId)
                || estadoId.Errors.Count == 0;
        }

        // POST: Proveedores/Inactivar/5
        private async Task<IActionResult> CambiarEstadoAsync(int id,bool activo,ProveedorFiltroViewModel filtro)
        {
            if (!EsIdValido(id))
            {
                return BadRequest(
                    "El identificador del proveedor no es válido.");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Los parámetros recibidos no son válidos.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (activo)
                {
                    await _proveedorService.ActivarAsync(id);
                }
                else
                {
                    await _proveedorService.InactivarAsync(id);
                }

                TempData[ClaveMensajeExito] = activo
                    ? "El proveedor se encuentra activo."
                    : "El proveedor se encuentra inactivo.";

                return RedirectToAction(nameof(Index), new
                {
                    Termino = filtro.Termino,
                    Activo = filtro.Activo,
                    Pagina = filtro.Pagina,
                    TamanoPagina = filtro.TamanoPagina
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }
    }
}