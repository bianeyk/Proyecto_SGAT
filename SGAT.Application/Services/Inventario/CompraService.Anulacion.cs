using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Compras;
using SGAT.Application.DTOs.Inventario;

namespace SGAT.Application.Services.Inventario;

public sealed partial class CompraService
{
    // Corrige una compra mal registrada sin borrarla: sus unidades salen con un ajuste y se registra de nuevo (RF-COM-07).
    public async Task AnularAsync(AnularCompraDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        var motivo = MotivoAnulacion(dto, idUsuario);
        var vista = await compras.DetalleAsync(dto.IdCompra, cancellationToken)
            ?? throw new KeyNotFoundException("Compra no encontrada.");
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await bloqueos.TomarAsync($"compra:proveedor:{vista.IdProveedor}");
        // Los mismos de Garantías, para que nadie abra un reclamo sobre estas unidades mientras se anula.
        // Y en su mismo orden, que es el del texto, para no esperarse entre sí.
        foreach (var recurso in vista.Lineas.SelectMany(l => l.Unidades)
                     .Select(u => $"garantias:lote:{u.IdLoteProducto}").Order(StringComparer.Ordinal))
            await bloqueos.TomarAsync(recurso);
        var compra = (await compras.DetalleAsync(dto.IdCompra, cancellationToken))!;
        if (compra.Anulacion is { } anterior)
        {
            if (anterior.Operacion == dto.Operacion) return;
            throw new InvalidOperationException("Esta compra ya estaba anulada.");
        }
        if (compra.ReclamoAbierto)
            throw new InvalidOperationException("Una unidad de esta compra tiene un reclamo abierto con el proveedor. Resuélvelo antes.");
        if (!compra.AdmiteAnulacion)
            throw new InvalidOperationException("Alguna unidad de esta compra ya no está disponible. Solo se anula completa y sin usar.");

        var unidades = compra.Lineas.SelectMany(l => l.Unidades).Select(u => new UnidadInventarioDto(u.IdLoteProducto)).ToList();
        try
        {
            await inventario.AplicarAsync(OperacionInventario.AjustarSalida, unidades,
                new(dto.Operacion, idUsuario, $"Anulación de la compra {compra.IdCompra}. {motivo}", IdProveedor: compra.IdProveedor),
                cancellationToken);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException or DbUpdateException })
        {
            throw new InvalidOperationException("Otra persona está moviendo estas unidades. Inténtalo de nuevo.", ex);
        }
        await transaccion.CommitAsync();
    }

    private static string MotivoAnulacion(AnularCompraDto dto, string idUsuario)
    {
        if (dto.Operacion == Guid.Empty || string.IsNullOrWhiteSpace(idUsuario))
            throw new ArgumentException("No se pudo identificar la operación. Vuelve a abrir la compra.");
        var motivo = TextNormalization.CollapseOptional(dto.Motivo) ?? throw new ArgumentException("Escribe el motivo.");
        return motivo.Length <= LongitudMotivo
            ? motivo
            : throw new ArgumentException($"El motivo no puede superar {LongitudMotivo} caracteres.");
    }
}
