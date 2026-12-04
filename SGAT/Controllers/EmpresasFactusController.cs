using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Web.Controllers;

[ApiController]
[Authorize(Roles = "Administrador,Gerente")]
[Route("api/factus/empresa")]
public sealed class EmpresasFactusController(IFactusService factus) : ControllerBase
{
    [HttpPut]
    [Consumes("application/json")]
    public async Task<IActionResult> ActualizarAsync(
        [FromBody] ActualizarEmpresaFactusDto empresa, CancellationToken cancellationToken)
    {
        if (empresa.CodigoOrganizacionLegal == "1" && string.IsNullOrWhiteSpace(empresa.Empresa))
            return BadRequest(new { message = "company es obligatorio para persona jurídica." });
        if (empresa.CodigoOrganizacionLegal == "2" &&
            (string.IsNullOrWhiteSpace(empresa.Nombres) || string.IsNullOrWhiteSpace(empresa.Apellidos)))
            return BadRequest(new { message = "names y surnames son obligatorios para persona natural." });
        if (empresa.CodigoOrganizacionLegal is not ("1" or "2"))
            return BadRequest(new { message = "legal_organization_code debe ser 1 o 2." });

        var respuesta = await factus.ActualizarEmpresaAsync(empresa, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPost("logo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(200 * 1024)]
    public async Task<IActionResult> ActualizarLogoAsync(
        [FromForm(Name = "image")] IFormFile? imagen, CancellationToken cancellationToken)
    {
        if (imagen is null || imagen.Length is <= 0 or >= 200 * 1024)
            return BadRequest(new { message = "Adjunta una imagen menor de 200 KB en el campo image." });

        var extension = Path.GetExtension(imagen.FileName).ToLowerInvariant();
        var tipoContenido = extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => null
        };
        if (tipoContenido is null || !EsImagenValida(imagen, extension))
            return BadRequest(new { message = "El logo debe ser una imagen PNG, JPG o JPEG válida." });

        await using var stream = imagen.OpenReadStream();
        var respuesta = await factus.ActualizarLogoEmpresaAsync(
            stream, imagen.FileName, tipoContenido, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    private static bool EsImagenValida(IFormFile imagen, string extension)
    {
        using var stream = imagen.OpenReadStream();
        using var reader = new BinaryReader(stream);
        var bytes = reader.ReadBytes((int)stream.Length);
        return extension == ".png" ? EsPngValido(bytes) : EsJpegValido(bytes);
    }

    private static bool EsPngValido(byte[] bytes) =>
        bytes.Length >= 24 &&
        bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
        LeerEnteroBigEndian(bytes, 16) is > 0 and <= 300 &&
        LeerEnteroBigEndian(bytes, 20) is > 0 and <= 300;

    private static bool EsJpegValido(byte[] bytes)
    {
        if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8) return false;
        for (var indice = 2; indice + 8 < bytes.Length;)
        {
            if (bytes[indice++] != 0xFF) continue;
            var marcador = bytes[indice++];
            if (marcador is 0xD8 or 0xD9 || marcador is >= 0xD0 and <= 0xD7) continue;
            var longitud = bytes[indice] << 8 | bytes[indice + 1];
            if (longitud < 2 || indice + longitud > bytes.Length) return false;
            if (marcador is >= 0xC0 and <= 0xC3 or >= 0xC5 and <= 0xC7 or >= 0xC9 and <= 0xCB or >= 0xCD and <= 0xCF)
            {
                var alto = bytes[indice + 3] << 8 | bytes[indice + 4];
                var ancho = bytes[indice + 5] << 8 | bytes[indice + 6];
                return ancho is > 0 and <= 300 && alto is > 0 and <= 300;
            }
            indice += longitud;
        }
        return false;
    }

    private static int LeerEnteroBigEndian(byte[] bytes, int indice) =>
        bytes[indice] << 24 | bytes[indice + 1] << 16 | bytes[indice + 2] << 8 | bytes[indice + 3];
}
