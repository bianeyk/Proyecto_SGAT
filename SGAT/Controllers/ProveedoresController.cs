using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;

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
    }
}