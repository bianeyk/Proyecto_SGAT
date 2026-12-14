using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services.Garantias;
using SGAT.SGAT.Domain.Enums;
using SGAT.Web.Security;
using SGAT.Web.ViewModels.Garantias;

namespace SGAT.Web.Controllers.Garantias;

public sealed class GarantiasProveedoresController(ConsultaGarantiasService consulta, IGestionGarantiasService gestion,
    IGarantiasContexto contexto) : GarantiasControllerBase(contexto)
{
    [HttpGet, EnableRateLimiting(RateLimitPolicies.Search)]
    public async Task<IActionResult> Index([FromQuery] FiltroGarantiasViewModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest("Filtros inválidos.");
        var resultado = await consulta.ProveedoresAsync(new(IdProveedor: filtro.IdProveedor, IdProducto: filtro.IdProducto,
            IdCliente: filtro.IdCliente, IdFactura: filtro.IdFactura, Estado: filtro.Estado, Pagina: new(filtro.Pagina)), ct);
        return View(new ListadoGarantiasViewModel<GarantiaProveedorResumenDto>(filtro, resultado));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var ficha = await consulta.ProveedorAsync(id, ct);
        if (ficha is null) return NotFound();
        var lote = await consulta.LoteAsync(ficha.Reclamo.IdLoteProducto, ct);
        var vigencia = lote is null ? new VigenciaGarantiaDto("Pendiente de verificación", null)
            : ConsultaGarantiasService.VigenciaProveedor(lote);
        var agrupado = ficha.Reclamo.ReferenciaEnvio is Guid referencia
            && (await consulta.ProveedoresAsync(new(ReferenciaEnvio: referencia, Pagina: new(1, 1)), ct)).TotalCount > 1;
        var porRecibir = ficha.TipoResolucion == TipoResolucionGarantiaProveedorEnum.CAMBIO_FISICO && ficha.IdLoteProductoReemplazo is null;
        return View(new DetalleProveedorViewModel(ficha, vigencia, agrupado, await consulta.DestinosAsync(ficha, ct), lote?.Propiedad,
            await consulta.CompensadaAsync(ficha, ct),
            await consulta.EventosProveedorAsync(id, ct),
            porRecibir || ficha.Reclamo.Estado is EstadoGarantiaProveedorEnum.ENVIADO or EstadoGarantiaProveedorEnum.EN_PROCESO
                ? await consulta.UnidadesNuevasAsync(id, ct)
                : []));
    }

    [HttpGet]
    public IActionResult Create(int? idLoteProducto, int? idGarantiaCliente, int? idSolicitudGarantia)
        => View(new RegistrarReclamoProveedorDto
        {
            IdLoteProducto = idLoteProducto ?? 0, IdGarantiaCliente = idGarantiaCliente, IdSolicitudGarantia = idSolicitudGarantia,
            Origen = idSolicitudGarantia.HasValue ? OrigenGarantiaProveedorEnum.CLIENTE
                : idLoteProducto.HasValue ? OrigenGarantiaProveedorEnum.BODEGA : null,
            Operacion = Guid.NewGuid()
        });

    [HttpPost]
    public Task<IActionResult> Create([FromForm] RegistrarReclamoProveedorDto dto, CancellationToken ct)
        => GuardarAsync(async () => RedirectToAction(nameof(Details), new { id = await gestion.RegistrarReclamoAsync(dto, ct) }),
            () => View(dto));

    [HttpPost]
    public Task<IActionResult> Despachar([FromForm] SeleccionEnvioGarantiasViewModel seleccion, CancellationToken ct)
        => GuardarAsync(async () =>
        {
            var reclamos = seleccion.Seleccionados.Select(id => new ReclamoParaEnvioDto
            {
                IdGarantiaProveedor = id, Version = seleccion.Versiones.GetValueOrDefault(id)
            }).ToArray();
            await gestion.EnviarAsync(new AgruparEnvioProveedorDto
            {
                Operacion = seleccion.Operacion, FechaEnvio = seleccion.FechaEnvio, Reclamos = reclamos
            }, ct);
            return RedirectToAction(nameof(Index));
        }, () => RedirectToAction(nameof(Grupo), new { id = seleccion.IdProveedor }));

    [HttpGet]
    public async Task<IActionResult> Grupo(int id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Proveedor inválido.");
        var pendientes = await consulta.ProveedoresAsync(new(IdProveedor: id,
            Estado: EstadoGarantiaProveedorEnum.PENDIENTE_ENVIO, Pagina: new(1, 100)), ct);
        return View(new GrupoEnvioGarantiasViewModel(id, Guid.NewGuid(), pendientes.Items));
    }

    [HttpGet]
    public async Task<IActionResult> Transporte(Guid referencia, CancellationToken ct)
    {
        if (referencia == Guid.Empty) return BadRequest("Referencia inválida.");
        var grupo = await consulta.ProveedoresAsync(new(ReferenciaEnvio: referencia, Pagina: new(1, 100)), ct);
        if (grupo.TotalCount is < 2 or > 100)
        {
            TempData["Error"] = "El reparto requiere un grupo de dos a cien reclamos.";
            return RedirectToAction(nameof(Index));
        }
        return View(new TransporteGrupoGarantiasViewModel(referencia, grupo.Items));
    }

    [HttpPost]
    public Task<IActionResult> Transporte([FromForm] RegistrarTransporteAgrupadoDto dto, CancellationToken ct)
        => GuardarAsync(async () =>
        {
            await gestion.RegistrarTransporteAgrupadoAsync(dto, ct);
            return RedirectToAction(nameof(Index));
        }, () => RedirectToAction(nameof(Transporte), new { referencia = dto.ReferenciaEnvio }));

    [HttpPost]
    public Task<IActionResult> Anular([FromRoute] int id, [FromForm] AnularReclamoProveedorDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.AnularAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Proceso([FromRoute] int id, [FromForm] RegistrarProcesoProveedorDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarProcesoAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Respuesta([FromRoute] int id, [FromForm] RegistrarRespuestaProveedorDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarRespuestaAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Recepcion([FromRoute] int id, [FromForm] RegistrarRecepcionProveedorDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarRecepcionAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Recuperacion([FromRoute] int id, [FromForm] RegistrarRecuperacionProveedorDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarRecuperacionAsync(id, dto, ct));

    [HttpPost]
    public Task<IActionResult> Destino([FromRoute] int id, [FromForm] RegistrarDestinoProveedorDto dto, CancellationToken ct)
        => CambiarAsync(id, () => gestion.RegistrarDestinoAsync(id, dto, ct));

    private Task<IActionResult> CambiarAsync(int id, Func<Task> cambiar)
        => GuardarAsync(async () =>
        {
            await cambiar();
            return RedirectToAction(nameof(Details), new { id });
        }, () => RedirectToAction(nameof(Details), new { id }));
}
