using System.Text.Json;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Cartera;

public sealed class CobrosFactura(
    ICarteraRepository cartera, IAppLockManager bloqueos, IFechaServidorService fechaServidor) : ICobrosFactura
{
    public Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken) =>
        cartera.FacturaDeOperacionAsync(operacion, cancellationToken);

    public async Task AplicarAsync(
        Factura factura, CobroInicialDto cobro, Func<Task> persistir, CancellationToken cancellationToken)
    {
        if (cobro.Operacion is Guid operacion) await ExigirNuevaAsync(operacion, cancellationToken);
        var enlazados = await EnlazarPagosAsync(factura, cancellationToken);
        var saldoAnterior = factura.SaldoPendiente;
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        var inicial = PagoInicial(factura, cobro, ahora);
        // Sin saldo no hay nada por vencer.
        if (factura.SaldoPendiente == 0) factura.FechaVencimiento = null;
        await persistir();

        if (inicial is not null) cartera.Agregar(ReglasPago.Registro(inicial, $"factura {factura.NumeroFactura}", saldoAnterior, ahora));
        if (enlazados.Count > 0 || cobro.Operacion.HasValue)
            cartera.Agregar(Registro(factura, cobro, enlazados, ahora));
        await cartera.GuardarAsync(cancellationToken);
    }

    // Dos envíos a la vez del mismo formulario esperan aquí, y el segundo ya encuentra la factura.
    private async Task ExigirNuevaAsync(Guid operacion, CancellationToken cancellationToken)
    {
        await bloqueos.TomarAsync($"factura:operacion:{operacion}");
        if (await cartera.FacturaDeOperacionAsync(operacion, cancellationToken) is not null)
            throw new InvalidOperationException("Esta factura ya se registró. Consúltala en la lista.");
    }

    // Los pagos de la orden pasan a su factura con sus fechas, medio y responsable. La deuda queda solo en la factura.
    private async Task<IReadOnlyList<int>> EnlazarPagosAsync(Factura factura, CancellationToken cancellationToken)
    {
        if (factura.IdOrdenServicio is not int idOrden) return [];
        var pagos = await cartera.PagosSinFacturaAsync(idOrden, cancellationToken);
        if (pagos.Count == 0) return [];
        if (factura.SaldoPendiente != factura.Total)
            throw new InvalidOperationException("La factura y la orden ya tienen pagos. No se pueden vincular sin definir cuáles corresponden a cada una.");
        foreach (var pago in pagos) ReglasPago.Aplicar(factura, pago);
        return pagos.Select(p => p.IdPagoCartera).ToList();
    }

    // Se recibe al facturar, así que su fecha es la de la factura.
    private static PagoCartera? PagoInicial(Factura factura, CobroInicialDto cobro, DateTime ahora)
    {
        if (cobro.Abono == 0) return null;
        var dto = new RegistrarPagoDto(0, cobro.Abono, factura.FechaFactura, cobro.Metodo, cobro.Referencia, cobro.Observacion, 0);
        var metodo = ReglasPago.Validar(dto, cobro.Usuario);
        ReglasPago.ValidarFecha(dto.Fecha, factura.FechaFactura, ahora);
        var pago = ReglasPago.Crear(dto, metodo, factura.IdCliente, cobro.Usuario, ahora);
        pago.IdOrdenServicio = factura.IdOrdenServicio;
        ReglasPago.Aplicar(factura, pago);
        return pago;
    }

    private static Auditoria Registro(Factura factura, CobroInicialDto cobro, IReadOnlyList<int> enlazados, DateTime ahora) => new()
    {
        Tabla = "Facturas", RegistroId = factura.IdFactura, IdUsuario = cobro.Usuario, Modulo = ReglasPago.Modulo,
        Accion = AccionAuditoriaEnum.INSERT, CreatedAt = ahora,
        Observacion = enlazados.Count > 0 ? "Pagos de la orden enlazados" : "Factura registrada",
        ValoresNuevos = JsonSerializer.Serialize(new
        {
            Evento = enlazados.Count > 0 ? "Pagos enlazados" : "Factura", cobro.Operacion, Pagos = enlazados,
            Detalle = enlazados.Count > 0
                ? $"La factura {factura.NumeroFactura} recibió {enlazados.Count} pagos de su orden. Saldo: {factura.SaldoPendiente.Pesos()}."
                : $"Factura {factura.NumeroFactura} por {factura.Total.Pesos()}."
        })
    };
}
