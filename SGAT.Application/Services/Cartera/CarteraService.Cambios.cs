using System.Text.Json;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Cartera;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Cartera;

// Todo cambio toma el bloqueo de la orden, el mismo de Órdenes, Taller, Facturación y Garantías.
public sealed partial class CarteraService
{
    private const string SaldoCambio = "El saldo cambió. Revisa los pagos registrados antes de continuar.";

    public async Task RegistrarPagoAsync(RegistrarPagoDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        var metodo = ReglasPago.Validar(dto, idUsuario);
        await using var transaccion = await transacciones.BeginTransactionAsync();
        var (orden, datos) = await CargarCobrableAsync(dto.Id, cancellationToken);
        if (datos.Facturas.Count > 0)
            throw new InvalidOperationException($"La orden ya tiene la factura {datos.Facturas[0].Numero}. Registra el pago en ella.");
        var saldo = ExigirSaldo(orden, datos, dto.SaldoVisto);
        if (dto.Abono > saldo) throw new InvalidOperationException($"El pago supera el saldo de {saldo.Pesos()}.");
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        ReglasPago.ValidarFecha(dto.Fecha, orden.FechaIngreso, ahora);

        var pago = ReglasPago.Crear(dto, metodo, orden.Equipo!.IdCliente, idUsuario, ahora);
        pago.IdOrdenServicio = orden.IdOrdenServicio;
        cartera.Agregar(pago);
        await cartera.GuardarAsync(cancellationToken);
        cartera.Agregar(ReglasPago.Registro(pago, $"orden {orden.Codigo}", saldo, ahora));
        // El historial lo ven también los técnicos: va sin importes.
        await historial.AnotarAsync(orden.IdOrdenServicio,
            dto.Abono == saldo ? "Orden pagada." : "Abono registrado en la orden.", idUsuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    public async Task AutorizarCreditoAsync(
        int idOrden, AutorizarCreditoDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        ValidarUsuario(idUsuario);
        var observaciones = Texto(dto.Observaciones);
        await using var transaccion = await transacciones.BeginTransactionAsync();
        var (orden, datos) = await CargarCobrableAsync(idOrden, cancellationToken);
        if (orden.ValorCredito.HasValue) throw new InvalidOperationException("La orden ya tiene un crédito autorizado.");
        if (orden.FechaCierreAdministrativo.HasValue) throw new InvalidOperationException("La orden ya está cerrada.");
        var saldo = ExigirSaldo(orden, datos, dto.SaldoVisto);
        await ExigirTrabajoRegistradoAsync(orden, cancellationToken);
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        if (dto.Vencimiento.Date < ahora.Date) throw new ArgumentException("El vencimiento no puede ser anterior a hoy.");

        orden.ValorCredito = saldo;
        orden.FechaVencimientoCredito = dto.Vencimiento.Date;
        orden.FechaAutorizacionCredito = ahora;
        orden.IdUsuarioAutorizaCredito = idUsuario;
        orden.ObservacionesCredito = observaciones;
        cartera.Agregar(Registro("OrdenesServicio", idOrden, "Crédito autorizado", null, new
        {
            Evento = "Crédito autorizado", Valor = saldo, Vencimiento = dto.Vencimiento.Date, Observaciones = observaciones,
            Detalle = $"Crédito por {saldo.Pesos()} con vencimiento el {dto.Vencimiento:dd/MM/yyyy}."
        }, idUsuario, ahora));
        await cartera.GuardarAsync(cancellationToken);
        await historial.AnotarAsync(idOrden, "Crédito autorizado.", idUsuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    // Ya entregado el equipo, el crédito es lo que respalda la deuda: no se retira.
    public async Task RetirarCreditoAsync(
        int idOrden, string? motivo, string idUsuario, CancellationToken cancellationToken = default)
    {
        ValidarUsuario(idUsuario);
        var porque = Texto(motivo) ?? throw new ArgumentException("Escribe el motivo.");
        await using var transaccion = await transacciones.BeginTransactionAsync();
        var orden = await CargarAsync(idOrden, cancellationToken);
        if (orden.ValorCredito is not decimal valor) throw new InvalidOperationException("La orden no tiene un crédito autorizado.");
        if (orden.FechaEntrega.HasValue)
            throw new InvalidOperationException("El equipo ya se entregó con ese crédito. No se puede retirar.");
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        cartera.Agregar(Registro("OrdenesServicio", idOrden, "Crédito retirado", new
        {
            Valor = valor, Vencimiento = orden.FechaVencimientoCredito, Autorizado = orden.FechaAutorizacionCredito,
            IdUsuarioAutoriza = orden.IdUsuarioAutorizaCredito, Observaciones = orden.ObservacionesCredito
        }, new { Evento = "Crédito retirado", Detalle = $"Crédito retirado antes de la entrega. Motivo: {porque}" }, idUsuario, ahora));
        orden.ValorCredito = null;
        orden.FechaVencimientoCredito = null;
        orden.FechaAutorizacionCredito = null;
        orden.IdUsuarioAutorizaCredito = null;
        orden.ObservacionesCredito = null;
        await cartera.GuardarAsync(cancellationToken);
        await historial.AnotarAsync(idOrden, "Crédito retirado antes de la entrega.", idUsuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    public async Task CambiarVencimientoOrdenAsync(
        int idOrden, CambiarVencimientoDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        ValidarUsuario(idUsuario);
        var motivo = Texto(dto.Motivo) ?? throw new ArgumentException("Escribe el motivo del cambio.");
        await using var transaccion = await transacciones.BeginTransactionAsync();
        var orden = await CargarAsync(idOrden, cancellationToken);
        if (orden.FechaAutorizacionCredito is not DateTime autorizado)
            throw new InvalidOperationException("La orden no tiene un crédito autorizado.");
        var datos = await ordenes.DatosCierreAsync(idOrden, cancellationToken);
        if (datos.Saldo(orden.CostoTotal) == 0) throw new InvalidOperationException("La deuda ya está pagada.");
        ValidarVencimiento(dto, orden.FechaVencimientoCredito, autorizado);
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        cartera.Agregar(CambioVencimiento("OrdenesServicio", idOrden, dto, motivo, idUsuario, ahora));
        orden.FechaVencimientoCredito = dto.Vencimiento.Date;
        await cartera.GuardarAsync(cancellationToken);
        await historial.AnotarAsync(idOrden, "Vencimiento del crédito modificado.", idUsuario, ahora, cancellationToken);
        await transaccion.CommitAsync();
    }

    public async Task CambiarVencimientoFacturaAsync(
        int idFactura, CambiarVencimientoDto dto, string idUsuario, CancellationToken cancellationToken = default)
    {
        ValidarUsuario(idUsuario);
        var motivo = Texto(dto.Motivo) ?? throw new ArgumentException("Escribe el motivo del cambio.");
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await bloqueos.TomarAsync(BloqueoOrden.Factura(idFactura));
        var factura = await facturas.CargarAsync(idFactura, cancellationToken)
            ?? throw new KeyNotFoundException("Factura no encontrada.");
        if (factura.IdOrdenServicio.HasValue)
            throw new InvalidOperationException("Esta factura es de una orden. El vencimiento se cambia en el crédito de la orden.");
        if (factura.Estado != EstadoFacturaEnum.PENDIENTE) throw new InvalidOperationException("La factura no tiene saldo por vencer.");
        if (factura.FacturaElectronicaSolicitada || factura.EstadoFacturaFactus is not null)
            throw new InvalidOperationException("La factura electrónica ya se preparó con su vencimiento. No se puede cambiar.");
        ValidarVencimiento(dto, factura.FechaVencimiento, factura.FechaFactura);
        var ahora = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        cartera.Agregar(CambioVencimiento("Facturas", idFactura, dto, motivo, idUsuario, ahora));
        factura.FechaVencimiento = dto.Vencimiento.Date;
        await cartera.GuardarAsync(cancellationToken);
        await transaccion.CommitAsync();
    }

    private static decimal ExigirSaldo(OrdenServicio orden, DatosCierreOrdenDto datos, decimal visto)
    {
        var saldo = datos.Saldo(orden.CostoTotal);
        if (saldo != visto) throw new InvalidOperationException(SaldoCambio);
        return saldo > 0 ? saldo : throw new InvalidOperationException("La orden ya está pagada.");
    }

    private static void ValidarVencimiento(CambiarVencimientoDto dto, DateTime? actual, DateTime desde)
    {
        if (actual?.Date != dto.VencimientoVisto?.Date)
            throw new InvalidOperationException("El vencimiento ya cambió. Recarga la página antes de continuar.");
        if (dto.Vencimiento.Date == actual?.Date) throw new ArgumentException("Elige una fecha distinta a la actual.");
        if (dto.Vencimiento.Date < desde.Date)
            throw new ArgumentException($"El vencimiento no puede ser anterior al {desde:dd/MM/yyyy}.");
    }

    private static Auditoria CambioVencimiento(
        string tabla, int id, CambiarVencimientoDto dto, string motivo, string usuario, DateTime ahora)
    {
        var anterior = dto.VencimientoVisto is DateTime fecha ? $"del {fecha:dd/MM/yyyy}" : "sin fecha";
        return Registro(tabla, id, "Cambio de vencimiento", new { Vencimiento = dto.VencimientoVisto }, new
        {
            Evento = "Cambio de vencimiento", Vencimiento = dto.Vencimiento.Date, Motivo = motivo,
            Detalle = $"Vencimiento {anterior} al {dto.Vencimiento:dd/MM/yyyy}. Motivo: {motivo}"
        }, usuario, ahora);
    }

    // Un crédito respalda trabajo y productos concretos. Una orden ya entregada no admite registrarlos después.
    private async Task ExigirTrabajoRegistradoAsync(OrdenServicio orden, CancellationToken cancellationToken)
    {
        if (!orden.FechaEntrega.HasValue && !await cartera.TieneTrabajoRegistradoAsync(orden.IdOrdenServicio, cancellationToken))
            throw new InvalidOperationException(
                "La orden no tiene servicios ni repuestos registrados. El técnico responsable debe reevaluarla y registrarlos antes del crédito.");
    }

    private async Task<OrdenServicio> CargarAsync(int idOrden, CancellationToken cancellationToken)
    {
        await bloqueos.TomarAsync(RegistroTaller.Bloqueo(idOrden));
        var orden = await ordenes.ObtenerAsync(idOrden, cancellationToken) ?? throw new KeyNotFoundException("Orden no encontrada.");
        return orden.IdGarantiaCliente.HasValue || orden.Equipo is null
            ? throw new InvalidOperationException("Las órdenes de garantía no se cobran desde Cartera.")
            : orden;
    }

    private async Task<(OrdenServicio, DatosCierreOrdenDto)> CargarCobrableAsync(int idOrden, CancellationToken cancellationToken)
    {
        var orden = await CargarAsync(idOrden, cancellationToken);
        var datos = await ordenes.DatosCierreAsync(idOrden, cancellationToken);
        return Impedimento(orden.IdEstadoServicio, orden.EstadoOrden, orden.CostoTotal, datos.CubiertaPorGarantia) is { } impedimento
            ? throw new InvalidOperationException(impedimento)
            : (orden, datos);
    }

    // También lo usa la consulta, para explicar por qué una orden no se puede cobrar.
    public static string? Impedimento(int idEstado, EstadoOrden progreso, decimal valor, bool cubierta) =>
        idEstado == EstadosServicioSistema.Cancelado ? "La orden está cancelada. Su cobro todavía no está definido."
        : !EstadoAtencion.TieneResultado(progreso) ? "La orden no tiene resultado técnico: su valor todavía puede cambiar."
        : cubierta ? "La orden está cubierta por una garantía aprobada."
        : valor <= 0 ? "La orden no tiene un valor por cobrar."
        : null;

    private static Auditoria Registro(
        string tabla, int id, string evento, object? anterior, object nuevo, string usuario, DateTime ahora) => new()
    {
        Tabla = tabla, RegistroId = id, IdUsuario = usuario, Modulo = ReglasPago.Modulo, Accion = AccionAuditoriaEnum.UPDATE,
        Observacion = evento, CreatedAt = ahora, ValoresNuevos = JsonSerializer.Serialize(nuevo),
        ValoresAnteriores = anterior is null ? null : JsonSerializer.Serialize(anterior)
    };

    private static void ValidarUsuario(string idUsuario)
    {
        if (string.IsNullOrWhiteSpace(idUsuario)) throw new ArgumentException("Usuario no válido.");
    }

    private static string? Texto(string? texto) => ReglasPago.Opcional(texto) is not { } limpio ? null
        : limpio.Length <= 500 ? limpio : throw new ArgumentException("El texto admite máximo 500 caracteres.");
}
