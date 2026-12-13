using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public partial class TecnicoRepository
{
    public Task<IntervencionOrdenDto> ConsultarIntervencionAsync(
        int ordenId, string notaInicial, CancellationToken cancellationToken = default)
        => _context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == ordenId)
            .Select(o => new IntervencionOrdenDto(
                o.Bitacoras.Any(b => b.Nota != notaInicial),
                _context.Auditorias.Any(a => a.Tabla == "OrdenesServicio" && a.Modulo == "Taller"
                    && a.RegistroId == ordenId && a.Observacion == "Reasignación de técnico"),
                o.DetallesProducto.Any() || _context.MovimientosInventario.Any(m => m.IdOrdenServicio == ordenId),
                o.Detalles.Any(),
                o.Abono != 0 || o.PagosCartera.Any() || _context.Facturas.Any(f => f.Estado != EstadoFacturaEnum.ANULADA
                    && (f.IdOrdenServicio == ordenId || f.Detalles.Any(d =>
                        d.OrdenServicioDetalle != null && d.OrdenServicioDetalle.IdOrdenServicio == ordenId))),
                _context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == ordenId && s.FechaCierre == null)))
            .SingleAsync(cancellationToken);

    public void RemoveDiagnostico(DiagnosticoTecnico diagnostico) =>
        _context.DiagnosticosTecnicos.Remove(diagnostico);

    public void AddAuditoria(Auditoria registro) => _context.Auditorias.Add(registro);
}
