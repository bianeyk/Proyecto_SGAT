using SGAT.Application.DTOs.Garantias;
using SGAT.Domain.Entities;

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
