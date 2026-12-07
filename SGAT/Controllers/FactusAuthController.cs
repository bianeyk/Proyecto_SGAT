using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Web.Controllers;

[ApiController]
[Authorize(Roles = "Administrador,Gerente")]
[Route("api/factus/auth")]
public sealed class FactusAuthController(IFactusAuthService autenticacion) : ControllerBase
{
    [HttpPost("refresh-token")]
    [Consumes("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> RenovarTokenAsync([FromBody] RenovarTokenFactusDto dto, CancellationToken cancellationToken)
    {
        var respuesta = await autenticacion.RenovarTokenAsync(dto, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPost("token")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ObtenerTokenAsync(CancellationToken cancellationToken)
    {
        var respuesta = await autenticacion.ObtenerTokenAsync(cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }
}
