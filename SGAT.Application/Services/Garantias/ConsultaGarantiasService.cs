using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

public sealed record VigenciaGarantiaDto(string Estado, DateTime? Vence);
public sealed record CoberturaClienteDto(GarantiaClienteResumenDto Cobertura, VigenciaGarantiaDto Vigencia);
public sealed record DetalleCoberturaDto(GarantiaClienteDetalleDto Detalle, VigenciaGarantiaDto Vigencia,
    PagedResult<SolicitudGarantiaResumenDto> Solicitudes, PagedResult<AtencionGarantiaResumenDto> AtencionesAnteriores);
public sealed record FichaSolicitudDto(SolicitudGarantiaDetalleDto Solicitud, IReadOnlyList<EventoGarantiaDto> Eventos,
    VigenciaGarantiaDto VigenciaAlRecibir, AvanceOrdenGarantiaDto? AvanceOrden);

public sealed class ConsultaGarantiasService(
    IGarantiasRepository garantias, IInventarioGarantiasRepository inventario, IGarantiasContexto contexto)
{
    public Task<PagedResult<GarantiaProveedorResumenDto>> ProveedoresAsync(
        FiltroGarantiasProveedorDto filtro, CancellationToken ct)
        => ConsultarAsync(() => garantias.BuscarProveedorAsync(filtro, ct));

    public Task<GarantiaProveedorDetalleDto?> ProveedorAsync(int id, CancellationToken ct)
        => ConsultarAsync(() => garantias.ObtenerProveedorAsync(id, ct));

    public Task<PagedResult<CostoReclamoProveedorDto>> CostosAsync(FiltroGarantiasProveedorDto filtro, CancellationToken ct)
        => ConsultarAsync(() => garantias.ConsultarCostosProveedorAsync(filtro, ct));

    public Task<AtencionGarantiaDetalleDto?> AtencionAsync(int id, CancellationToken ct)
        => ConsultarAsync(() => garantias.ObtenerAtencionAsync(id, ct));

    public Task<PagedResult<SolicitudGarantiaResumenDto>> SolicitudesAsync(FiltroSolicitudesGarantiaDto filtro, CancellationToken ct)
        => ConsultarAsync(() => garantias.BuscarSolicitudesAsync(filtro, ct));

    public Task<IReadOnlyList<TecnicoGarantiaDto>> TecnicosAsync(CancellationToken ct)
        => ConsultarAsync(() => garantias.ConsultarTecnicosAsync(ct));

    public Task<FichaSolicitudDto?> SolicitudAsync(int id, CancellationToken ct)
        => ConsultarAsync(() => FichaAsync(id, ct));

    // El técnico solo ve las garantías que tiene asignadas, sin los costos internos.
    public Task<PagedResult<SolicitudGarantiaResumenDto>> AsignadasAsync(EstadoSolicitudGarantiaEnum? estado, int pagina, CancellationToken ct)
        => garantias.BuscarSolicitudesAsync(new(Estado: estado, IdTecnico: Tecnico, Pagina: new(pagina)), ct);

    public async Task<FichaSolicitudDto?> AsignadaAsync(int id, CancellationToken ct)
    {
        var tecnico = Tecnico;
        var ficha = await FichaAsync(id, ct);
        return ficha?.Solicitud.IdTecnico != tecnico ? null : ficha with
        {
            Solicitud = ficha.Solicitud with { Costos = new(null, null, null) },
            Eventos = ficha.Eventos.Where(e => e.Evento != EventoCostos).ToList()
        };
    }

    internal const string EventoCostos = "Costos internos";

    private string Tecnico => contexto.IdTecnico ?? throw new UnauthorizedAccessException();

    private async Task<FichaSolicitudDto?> FichaAsync(int id, CancellationToken ct)
    {
        if (await garantias.ObtenerSolicitudAsync(id, ct) is not { } solicitud)
            return null;
        return new(solicitud, await garantias.ConsultarEventosAsync(id, ct), await VigenciaAlRecibirAsync(solicitud.Resumen, ct),
            solicitud.IdOrdenServicio is int orden ? await garantias.ConsultarAvanceOrdenAsync(orden, ct) : null);
    }

    private async Task<VigenciaGarantiaDto> VigenciaAlRecibirAsync(SolicitudGarantiaResumenDto solicitud, CancellationToken ct)
        => solicitud.IdGarantiaCliente is int id && await garantias.ObtenerClienteAsync(id, ct) is { } cobertura
            ? VigenciaCliente(cobertura.Garantia, await garantias.ConsultarSuspensionesAsync(id, ct), solicitud.FechaRecepcion)
            : new("Sin garantía registrada", null);

    public Task<IReadOnlyList<LineaFacturadaDto>> LineasFacturaAsync(int idFactura, CancellationToken ct)
        => ConsultarAsync(() => garantias.ConsultarLineasFacturaAsync(idFactura, ct));

    public Task<OrdenReclamableDto?> OrdenReclamableAsync(int idOrden, CancellationToken ct)
        => ConsultarAsync(() => garantias.ConsultarOrdenReclamableAsync(idOrden, ct));

    public Task<ClienteReclamanteDto?> ReclamanteAsync(int idCliente, CancellationToken ct)
        => ConsultarAsync(() => garantias.ConsultarReclamanteAsync(idCliente, ct));

    public Task<OrigenReclamacionDto> OrigenAsync(string texto, CancellationToken ct)
        => ConsultarAsync(() => garantias.BuscarOrigenAsync(texto, ct));

    // Null si la solicitud ya tiene garantía o ya se decidió.
    public Task<ReconocimientoDto?> PorReconocerAsync(SolicitudGarantiaDetalleDto solicitud, CancellationToken ct)
        => ConsultarAsync(() => ReconocimientosGarantia.DeAsync(garantias, solicitud, ct));

    // Para el Administrador y el Gerente. El técnico no la ve y la decisión no depende de ella.
    public async Task<IReadOnlyList<DeudaGarantiaDto>> DeudaAsync(SolicitudGarantiaDetalleDto solicitud, CancellationToken ct)
    {
        var hoy = GestionGarantiasService.AhoraColombia().Date;
        return (await ConsultarAsync(() => garantias.ConsultarDeudaAsync(solicitud.IdFactura, solicitud.IdOrdenOrigen, ct)))
            .Select(d => d with { DiasMora = d.Saldo > 0 && d.FechaVencimiento is DateTime vence ? Math.Max(0, (hoy - vence).Days) : 0 }).ToList();
    }

    public Task<PagedResult<LoteGarantiasDto>> LotesAsync(FiltroLotesGarantiasDto filtro, CancellationToken ct)
        => ConsultarAsync(() => inventario.BuscarLotesAsync(filtro, ct));

    public Task<LoteGarantiasDto?> LoteAsync(int id, CancellationToken ct)
        => ConsultarAsync(() => inventario.ObtenerLoteAsync(id, ct));

    // Unidades propias con las que se puede reponer la que cubre una garantía, de la más antigua a la más nueva.
    public async Task<IReadOnlyList<LoteGarantiasDto>> UnidadesParaReponerAsync(
        int idLoteProducto, CancellationToken ct, params EstadoLoteProductoEnum[] estados)
    {
        if (await LoteAsync(idLoteProducto, ct) is not { } original) return [];
        var unidades = new List<LoteGarantiasDto>();
        foreach (var estado in estados)
            unidades.AddRange((await LotesAsync(new(original.IdProducto, Estado: estado,
                Pagina: new(1, PaginaGarantiasDto.TamanoMaximo), SoloPropiasSinReclamo: true), ct)).Items);
        return unidades.Where(u => u.IdLoteProducto != idLoteProducto).ToList();
    }

    public async Task<IReadOnlyList<DestinoFisicoGarantiaProveedorEnum>> DestinosAsync(GarantiaProveedorDetalleDto reclamo, CancellationToken ct)
    {
        var unidad = await LoteAsync(reclamo.Reclamo.IdLoteProducto, ct);
        return DestinosProveedor.Permitidos(
            reclamo.FechaRecepcion.HasValue, unidad?.Propiedad, await CompensadaAsync(reclamo, ct), contexto.EsAdministrador);
    }

    public async Task<bool> CompensadaAsync(GarantiaProveedorDetalleDto reclamo, CancellationToken ct)
    {
        var unidad = await LoteAsync(reclamo.Reclamo.IdLoteProducto, ct);
        var nueva = reclamo.IdLoteProductoReemplazo is int id ? await LoteAsync(id, ct) : null;
        return DestinosProveedor.Compensada(
            reclamo.TipoResolucion, nueva?.CostoUnitario, reclamo.Costos.ValorRecuperado, unidad?.CostoUnitario);
    }

    public async Task<IReadOnlyList<LoteGarantiasDto>> UnidadesNuevasAsync(int idReclamo, CancellationToken ct)
    {
        var unidades = new List<LoteGarantiasDto>();
        foreach (var id in await ConsultarAsync(() => garantias.UnidadesNuevasDelReclamoAsync(idReclamo, ct)))
            if (await LoteAsync(id, ct) is { } unidad) unidades.Add(unidad);
        return unidades;
    }

    public Task<IReadOnlyList<EventoGarantiaDto>> EventosProveedorAsync(int id, CancellationToken ct)
        => ConsultarAsync(() => garantias.ConsultarEventosProveedorAsync(id, ct));

    public Task<SustitucionGarantiaDto?> SustitucionAsync(int idSolicitud, CancellationToken ct)
        => ConsultarAsync(() => garantias.SustitucionDeSolicitudAsync(idSolicitud, ct));

    public Task<PagedResult<MovimientoGarantiasDto>> MovimientosAsync(FiltroMovimientosGarantiasDto filtro, CancellationToken ct)
        => ConsultarAsync(() => inventario.BuscarMovimientosAsync(filtro, ct));

    private Task<T> ConsultarAsync<T>(Func<Task<T>> consulta)
        => contexto.IdGestor is not null ? consulta() : throw new UnauthorizedAccessException();

    public async Task<PagedResult<CoberturaClienteDto>> ClientesAsync(FiltroGarantiasClienteDto filtro, CancellationToken ct)
    {
        var pagina = await ConsultarAsync(() => garantias.BuscarClienteAsync(filtro, ct));
        if (pagina.Items.Count == 0)
            return new PagedResult<CoberturaClienteDto> { TotalCount = pagina.TotalCount };
        var ids = pagina.Items.Select(g => g.IdGarantiaCliente).ToArray();
        var suspensiones = (await garantias.ConsultarSuspensionesAsync(ids, ct)).ToLookup(s => s.IdGarantiaCliente);
        var hoy = GestionGarantiasService.AhoraColombia();
        return new PagedResult<CoberturaClienteDto>
        {
            TotalCount = pagina.TotalCount,
            Items = pagina.Items.Select(g => new CoberturaClienteDto(g, VigenciaCliente(g, suspensiones[g.IdGarantiaCliente], hoy))).ToList()
        };
    }

    public async Task<DetalleCoberturaDto?> ClienteAsync(FiltroAtencionesGarantiaDto filtro, CancellationToken ct)
    {
        var ficha = await ConsultarAsync(() => garantias.ObtenerClienteAsync(filtro.IdGarantiaCliente, ct));
        if (ficha is null)
            return null;
        var suspensiones = await garantias.ConsultarSuspensionesAsync(filtro.IdGarantiaCliente, ct);
        return new(ficha, VigenciaCliente(ficha.Garantia, suspensiones, GestionGarantiasService.AhoraColombia()),
            await garantias.BuscarSolicitudesAsync(new(filtro.IdGarantiaCliente, Pagina: filtro.Pagina), ct),
            await garantias.BuscarAtencionesAsync(filtro, ct));
    }

    public static VigenciaGarantiaDto VigenciaProveedor(LoteGarantiasDto lote)
    {
        if (!lote.IdCompraDetalle.HasValue)
            return new("No aplica", null);
        if (!lote.IdProveedor.HasValue)
            return new("Pendiente de verificación", null);
        if (lote.GarantiaProveedorDias == 0)
            return new("Sin cobertura registrada", null);
        if (!lote.EsIndividualizado)
            return new("Pendiente de verificación", lote.FechaFinGarantiaProveedor);
        return Clasificar(lote.FechaFinGarantiaProveedor, GestionGarantiasService.AhoraColombia());
    }

    internal static VigenciaGarantiaDto VigenciaCliente(
        GarantiaClienteResumenDto garantia, IEnumerable<SuspensionGarantiaDto> suspensiones, DateTime ahora)
    {
        if (garantia.Estado is EstadoGarantiaEnum.ANULADA or EstadoGarantiaEnum.SUSTITUIDA)
            return new(garantia.Estado == EstadoGarantiaEnum.ANULADA ? "Anulada" : "Sustituida", null);
        if (garantia.GarantiaDias <= 0)
            return new("Sin cobertura registrada", null);
        var intervalos = suspensiones.Where(i => i.Cobertura == CoberturaGarantiaEnum.APROBADA && i.Inicio < ahora)
            .Select(i => (Inicio: i.Inicio > garantia.FechaInicio ? i.Inicio : garantia.FechaInicio,
                Fin: i.Fin is DateTime fin && fin < ahora ? fin : ahora));
        var vence = garantia.FechaFinOriginal;
        var anterior = garantia.FechaInicio;
        foreach (var (inicio, fin) in intervalos.OrderBy(i => i.Inicio))
        {
            if (inicio > vence)
                break;
            var desde = inicio > anterior ? inicio : anterior;
            if (fin <= desde)
                continue;
            vence += fin - desde;
            anterior = fin;
        }
        return ahora < garantia.FechaInicio ? new("Aún no inicia", vence) : Clasificar(vence, ahora);
    }

    private static VigenciaGarantiaDto Clasificar(DateTime? fecha, DateTime ahora)
        => fecha is not DateTime vence ? new("Pendiente de verificación", null)
            : new(vence < ahora ? "Vencida" : vence <= ahora.AddDays(30) ? "Próxima a vencer" : "Vigente", vence);

    public static decimal? NetoProveedor(CostosGarantiaProveedorDto costos)
        => costos.CostoEnvio + costos.CostoRetorno - costos.ValorRecuperado;

    public static decimal? NetoAtencion(CostosAtencionGarantiaDto costos)
        => costos.CostoManoObraInterna + costos.CostoServicioExterno + costos.OtrosCostosGarantia;

    public async Task<decimal?> NetoDocumentadoAsync(AtencionGarantiaResumenDto atencion, CancellationToken ct)
    {
        if (atencion.FechaEntrega is null || NetoAtencion(atencion.Costos) is not decimal internos)
            return null;
        var datos = await ConsultarAsync(() => garantias.ConsultarEconomiaOrdenAsync(atencion.IdOrdenServicio, ct));
        var proveedor = datos.CostosProveedor.Select(NetoProveedor).ToArray();
        if (proveedor.Any(n => n is null) || !InventarioCompleto(datos))
            return null;
        return internos + datos.Movimientos.Sum(m => m.CostoUnitario * m.Cantidad) + proveedor.Sum();
    }

    private static bool InventarioCompleto(EconomiaOrdenGarantiaDto datos)
    {
        if (datos.Movimientos.Any(m => m.IdLote is null || m.CostoUnitario is null || m.Operacion is null || m.Linea is null)
            || datos.Movimientos.Select(m => (m.Operacion, m.Linea)).Distinct().Count() != datos.Movimientos.Count)
            return false;

        var consumidos = datos.Movimientos.Where(m => m.Tipo == TipoMovimientoEnum.CONSUMO_SERVICIO)
            .GroupBy(m => m.IdLote.GetValueOrDefault())
            .ToDictionary(g => g.Key, g => g.Sum(m => (long)m.Cantidad));
        var reemplazos = datos.Movimientos.Where(m => m.Tipo == TipoMovimientoEnum.SALIDA_REEMPLAZO_CLIENTE).ToArray();
        return consumidos.Count == datos.RepuestosEntregados.Count
            && datos.RepuestosEntregados.All(r => consumidos.GetValueOrDefault(r.IdLote) == r.Cantidad)
            && reemplazos.All(m => m.Cantidad == 1)
            && datos.Reemplazos.Order().SequenceEqual(reemplazos.Select(m => m.IdLote).Order());
    }
}
