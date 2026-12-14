using SGAT.Application.DTOs;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// Lo que el Administrador o el Gerente resuelve antes de entregar: el cobro y los plazos de garantía.
public sealed partial class OrdenServicioService
{
    private static bool SinCobro(decimal costo, DatosCierreOrdenDto datos) =>
        costo <= 0 && !datos.CubiertaPorGarantia && datos.Facturas.Count == 0;

    // Con cobro, la entrega exige el pago completo o un crédito autorizado. La factura puede venir después.
    // Sin cobro no se inventa ninguna: si había algo que cobrar, queda quién lo autorizó y por qué.
    private async Task<string?> ExigirCobroAsync(OrdenServicio orden, DatosCierreOrdenDto datos, string? motivo)
    {
        if (datos.CubiertaPorGarantia) return null;
        var saldo = datos.Saldo(orden.CostoTotal);
        if (saldo > 0 && !datos.ConCredito)
            throw new InvalidOperationException(
                $"El cliente debe {saldo.Pesos()}. Registra el pago o autoriza el crédito antes de entregar el equipo.");
        if (datos.Facturas.Count > 0 || orden.CostoTotal > 0) return null;
        if (!await repository.TieneCobrablesAsync(orden.IdOrdenServicio, default)) return null;
        return Texto(motivo, 500) ?? throw new ArgumentException(
            "El costo de la orden es cero y hay servicios o repuestos con precio, o no quedó registrado qué servicio se hizo. Escribe el motivo para entregarla sin cobro.");
    }

    // El historial lo ven todos los técnicos: el motivo queda solo para el Administrador y el Gerente.
    private void ConfirmarSinCobro(OrdenServicio orden, string motivo, string usuario, DateTime ahoraServidor)
    {
        repository.RegistrarCambio(orden, RegistroTaller.Crear(orden, RegistroTaller.EntregaSinCobro, motivo, usuario, ahoraServidor));
        RegistrarHistorial(orden, orden.IdEstadoServicio, usuario, "Entrega sin cobro confirmada.", ahoraServidor);
    }

    // Después de la entrega los plazos quedan fijos: las garantías ya empezaron.
    public async Task DefinirGarantiaAsync(int id, DefinirGarantiaOrdenDto dto, string idUsuario)
    {
        ValidarUsuario(idUsuario);
        await using var transaction = await transactions.BeginTransactionAsync();
        await bloqueos.TomarAsync(RegistroTaller.Bloqueo(id));
        var orden = await ObtenerEditableAsync(id, dto.Version, default);
        var cambiaGeneral = orden.GarantiaDias != dto.Dias;
        if (cambiaGeneral) await ValidarPlazoGeneralAsync(orden, dto.Dias);
        var cambios = new List<string>();
        if (cambiaGeneral) cambios.Add($"Garantía general: de {Dias(orden.GarantiaDias)} a {Dias(dto.Dias)}.");
        cambios.AddRange(await repuestos.AjustarGarantiasAsync(id, dto.Repuestos, default));
        if (cambios.Count == 0) return;

        var ahoraServidor = await fechaServidor.ObtenerFechaHoraActualAsync();
        var detalle = string.Join(" ", cambios);
        repository.RegistrarCambio(orden, RegistroTaller.Crear(orden,
            cambiaGeneral ? RegistroTaller.PlazoGeneral : RegistroTaller.PlazoRepuestos, detalle, idUsuario, ahoraServidor));
        orden.GarantiaDias = dto.Dias;
        RegistrarHistorial(orden, orden.IdEstadoServicio, idUsuario, detalle, ahoraServidor);
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
    }

    private async Task ValidarPlazoGeneralAsync(OrdenServicio orden, int? dias)
    {
        if ((await repository.DatosCierreAsync(orden.IdOrdenServicio, default)).CubiertaPorGarantia)
            throw new InvalidOperationException("Esta orden la cubre una garantía aprobada y conserva su plazo. Solo se ajustan los repuestos.");
        if (dias.HasValue && orden.EstadoOrden == EstadoOrden.NoReparable)
            throw new InvalidOperationException("El equipo no se reparó: no hay un servicio que cubrir. Solo se ajustan los repuestos.");
        if (dias is int valor) politica.Exigir(valor, null);
        else if (orden.EstadoOrden == EstadoOrden.Finalizado)
            throw new ArgumentException("Indica los días de garantía del servicio: la reparación está finalizada.");
    }

    private static string Dias(int? dias) => dias is int valor ? $"{valor} días" : "sin plazo";
}
