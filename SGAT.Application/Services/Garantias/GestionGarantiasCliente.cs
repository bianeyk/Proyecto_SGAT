using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

public sealed partial class GestionGarantiasService
{
    // Atenciones antiguas, guardadas como órdenes. Las nuevas van en GestionSolicitudesGarantia.
    public Task RegistrarCostosAtencionAsync(int id, RegistrarCostosAtencionDto dto, CancellationToken ct = default)
        => CambiarAtencionAsync(id, dto, "Costos internos", orden =>
        {
            var anterior = new { orden.CostoManoObraInterna, orden.CostoServicioExterno, orden.OtrosCostosGarantia };
            orden.CostoManoObraInterna = Importe(dto.CostoManoObraInterna);
            orden.CostoServicioExterno = Importe(dto.CostoServicioExterno);
            orden.OtrosCostosGarantia = Importe(dto.OtrosCostosGarantia);
            return new { anterior, orden.CostoManoObraInterna, orden.CostoServicioExterno, orden.OtrosCostosGarantia };
        }, ct);

    public Task RegistrarDefectoAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.BloquearDefecto, ct);

    public Task IniciarRevisionAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.IniciarRevision, ct);

    public Task RecuperarUnidadAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.RecuperarUnidad, ct);

    public Task DarDeBajaAsync(RegistrarProductoDefectuosoDto dto, CancellationToken ct = default)
        => CambiarUnidadAsync(dto, AccionInventarioGarantia.DarDeBaja, ct);

    private Task CambiarUnidadAsync(RegistrarProductoDefectuosoDto dto, AccionInventarioGarantia accion, CancellationToken ct)
    {
        Validar(dto);
        var clave = ClaveOperacion($"lote:{dto.IdLoteProducto}:{accion}", dto.Operacion);
        var motivo = dto.Motivo.Trim();
        var huella = HuellaSolicitud(new { motivo });
        return EjecutarAsync([$"garantias:lote:{dto.IdLoteProducto}"], async () =>
        {
            if (await BuscarReintentoAsync(clave, huella, ct) is not null)
                return true;
            var escritor = Escritor();
            var lote = Existente(await cambios.CargarLoteAsync(dto.IdLoteProducto, ct));
            ComprobarVersion(lote.Version, dto.Version);
            ValidarUnidadLocal(lote, accion);
            await escritor.AplicarAsync(new(lote.IdLoteProducto, accion,
                dto.Operacion, 1, Actor, motivo), ct);
            Auditar(nameof(LoteProducto), lote.IdLoteProducto, clave, new { HuellaSolicitud = huella, motivo, dto.Operacion, accion });
            return true;
        }, ct);
    }

    private static void ValidarUnidadLocal(LoteProducto lote, AccionInventarioGarantia accion)
    {
        Exigir(lote.EsIndividualizado && lote.Propiedad == PropiedadLoteProductoEnum.DEL_LOCAL
            && lote.Custodia == CustodiaLoteProductoEnum.LOCAL, "La operación requiere una unidad propia verificada en el local.");
        var permitido = accion switch
        {
            AccionInventarioGarantia.BloquearDefecto => lote.Estado is EstadoLoteProductoEnum.DISPONIBLE or EstadoLoteProductoEnum.RESERVADO,
            AccionInventarioGarantia.IniciarRevision => lote.Estado == EstadoLoteProductoEnum.DEFECTUOSO,
            AccionInventarioGarantia.RecuperarUnidad => lote.Estado == EstadoLoteProductoEnum.EN_REVISION,
            AccionInventarioGarantia.DarDeBaja => lote.Estado is EstadoLoteProductoEnum.DEFECTUOSO or EstadoLoteProductoEnum.EN_REVISION,
            _ => false
        };
        Exigir(permitido, "La unidad no está en un estado válido para esta operación.");
    }

    private async Task CambiarAtencionAsync(int id, CambioVersionadoGarantiaDto dto, string operacion,
        Func<OrdenServicio, object> aplicar, CancellationToken ct)
    {
        _ = Actor;
        Validar(dto);
        var atencion = await ObtenerAtencionParaCambioAsync(id, ct);
        await EjecutarAsync(RecursosAtencion(id, atencion.IdGarantiaCliente), async () =>
        {
            var orden = await CargarAtencionVersionadaAsync(id, atencion.IdGarantiaCliente, dto.Version, ct);
            Auditar(nameof(OrdenServicio), id, operacion, aplicar(orden));
            return true;
        }, ct);
    }

    private static string[] RecursosAtencion(int idOrden, int idGarantia)
        => [$"garantias:orden:{idOrden}", $"garantias:cliente:{idGarantia}"];

    private async Task<AtencionGarantiaDetalleDto> ObtenerAtencionParaCambioAsync(int id, CancellationToken ct)
        => Existente(await EjecutarConManejoPersistenciaAsync(() => consultas.ObtenerAtencionAsync(id, ct)));

    private async Task<OrdenServicio> CargarAtencionVersionadaAsync(
        int id, int idGarantia, byte[]? version, CancellationToken ct)
    {
        var orden = Existente(await cambios.CargarOrdenAsync(id, ct));
        Exigir(orden.IdGarantiaCliente == idGarantia, "La garantía asociada cambió. Vuelva a consultar la atención.");
        ComprobarVersion(orden.Version, version);
        return orden;
    }
}
