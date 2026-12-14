using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Cartera;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Services;
using SGAT.Application.Services.Cartera;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed partial class CarteraRepository(ApplicationDbContext context) : ICarteraRepository
{
    public Task<bool> TieneTrabajoRegistradoAsync(int idOrden, CancellationToken cancellationToken) =>
        context.OrdenesServicio.AnyAsync(o => o.IdOrdenServicio == idOrden && (o.Detalles.Any()
            || o.DetallesProducto.Any(p => p.Estado == EstadoOrdenServicioProductoEnum.INSTALADO
                || p.Estado == EstadoOrdenServicioProductoEnum.ENTREGADO)), cancellationToken);

    public async Task<IReadOnlyList<PagoCartera>> PagosSinFacturaAsync(int idOrden, CancellationToken cancellationToken) =>
        await context.PagosCartera.Where(p => p.IdOrdenServicio == idOrden && p.IdFactura == null)
            .OrderBy(p => p.IdPagoCartera).ToListAsync(cancellationToken);

    public Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken)
    {
        var clave = operacion.ToString();
        return context.Auditorias.AsNoTracking()
            .Where(a => a.Tabla == "Facturas" && a.Modulo == ReglasPago.Modulo && a.ValoresNuevos!.Contains(clave))
            .Select(a => (int?)a.RegistroId).FirstOrDefaultAsync(cancellationToken);
    }

    public void Agregar(PagoCartera pago) => context.PagosCartera.Add(pago);

    public void Agregar(Auditoria registro) => context.Auditorias.Add(registro);

    public async Task GuardarAsync(CancellationToken cancellationToken)
    {
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException ex)
        { throw new InvalidOperationException("Los datos cambiaron. Recarga la página antes de guardar.", ex); }
    }

    public Task<IReadOnlyList<EventoCarteraDto>> EventosFacturaAsync(int idFactura, CancellationToken cancellationToken) =>
        EventosAsync("Facturas", idFactura, cancellationToken);

    // "Factura registrada" solo identifica el formulario: no es algo que haya que revisar.
    private async Task<IReadOnlyList<EventoCarteraDto>> EventosAsync(string tabla, int id, CancellationToken cancellationToken)
    {
        var registros = await context.Auditorias.AsNoTracking()
            .Where(a => a.Tabla == tabla && a.RegistroId == id && a.Modulo == ReglasPago.Modulo && a.Observacion != "Factura registrada")
            .OrderByDescending(a => a.IdAuditoria)
            .Select(a => new
            {
                a.CreatedAt, a.Observacion, a.ValoresNuevos,
                Usuario = a.Usuario.NombreCompleto == "" ? a.Usuario.UserName! : a.Usuario.NombreCompleto
            }).ToListAsync(cancellationToken);
        return registros.Select(a => new EventoCarteraDto(
            a.CreatedAt, a.Usuario, a.Observacion ?? "", DetalleRegistro.De(a.ValoresNuevos))).ToList();
    }

    public async Task<CuentaOrdenDto?> CuentaOrdenAsync(int idOrden, CancellationToken cancellationToken)
    {
        var orden = await context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdOrdenServicio == idOrden && o.IdGarantiaCliente == null && o.Equipo != null)
            .Select(o => new
            {
                o.IdEstadoServicio, o.EstadoOrden,
                Cubierta = context.SolicitudesGarantia.Any(s =>
                    s.IdOrdenServicio == idOrden && s.Decision == CoberturaGarantiaEnum.APROBADA),
                Cuenta = new CuentaOrdenDto
                {
                    IdOrdenServicio = idOrden, Codigo = o.Codigo, IdCliente = o.Equipo!.IdCliente, Cliente = o.Equipo.Cliente.Nombre,
                    FechaIngreso = o.FechaIngreso, FechaEntrega = o.FechaEntrega, Cerrada = o.FechaCierreAdministrativo != null,
                    Valor = o.CostoTotal,
                    Credito = o.ValorCredito == null ? null : new CreditoOrdenDto(o.ValorCredito.Value,
                        o.FechaVencimientoCredito!.Value, o.FechaAutorizacionCredito!.Value,
                        o.UsuarioAutorizaCredito!.NombreCompleto, o.ObservacionesCredito)
                }
            }).SingleOrDefaultAsync(cancellationToken);
        if (orden is null) return null;
        var facturas = await context.Facturas.AsNoTracking().DeOrden(idOrden).Vigentes().OrderBy(f => f.IdFactura)
            .Select(f => new { f.IdFactura, f.NumeroFactura, f.SaldoPendiente }).ToListAsync(cancellationToken);
        var pagos = await PagosAsync(idOrden, facturas.Select(f => f.IdFactura).ToList(), cancellationToken);
        var impedimento = CarteraService.Impedimento(
            orden.IdEstadoServicio, orden.EstadoOrden, orden.Cuenta.Valor, orden.Cubierta);
        return orden.Cuenta with
        {
            Pagos = pagos, Impedimento = impedimento,
            Eventos = await EventosAsync("OrdenesServicio", idOrden, cancellationToken),
            IdFactura = facturas.FirstOrDefault()?.IdFactura, NumeroFactura = facturas.FirstOrDefault()?.NumeroFactura,
            Saldo = facturas.Count > 0 ? facturas.Sum(f => f.SaldoPendiente)
                : impedimento is null ? orden.Cuenta.Valor - pagos.Sum(p => p.Abono) : 0
        };
    }

    private async Task<IReadOnlyList<PagoFacturaDto>> PagosAsync(
        int idOrden, IReadOnlyCollection<int> facturas, CancellationToken cancellationToken) =>
        await context.PagosCartera.AsNoTracking()
            .Where(p => p.IdOrdenServicio == idOrden || (p.IdFactura != null && facturas.Contains(p.IdFactura.Value)))
            .OrderByDescending(p => p.IdPagoCartera).Select(PagosFacturaRepository.ADto(context)).ToListAsync(cancellationToken);
}
