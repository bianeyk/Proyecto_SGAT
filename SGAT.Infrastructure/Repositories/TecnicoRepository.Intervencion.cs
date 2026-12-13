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
                _context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == ordenId && s.FechaCierre == null),
                _context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == ordenId
                    && (s.Estado == EstadoSolicitudGarantiaEnum.LISTA_ENTREGA || s.Estado == EstadoSolicitudGarantiaEnum.CERRADA))))
            .SingleAsync(cancellationToken);

    public void RemoveDiagnostico(DiagnosticoTecnico diagnostico) =>
        _context.DiagnosticosTecnicos.Remove(diagnostico);

    public async Task<AutoriaDiagnosticoDto?> ObtenerAutoriaDiagnosticoAsync(
        int ordenId, string evento, string notaInicial, string notaDiagnostico, CancellationToken cancellationToken = default)
        => await Registros(ordenId, evento).OrderByDescending(a => a.IdAuditoria)
                .Select(a => new AutoriaDiagnosticoDto(a.IdUsuario, a.CreatedAt)).FirstOrDefaultAsync(cancellationToken)
            ?? await _context.HistorialServicios.AsNoTracking()
                .Where(h => h.IdOrdenServicio == ordenId && h.Comentario != null
                    && (h.Comentario.StartsWith(notaInicial) || h.Comentario.StartsWith(notaDiagnostico)))
                .OrderByDescending(h => h.IdHistorialServicio)
                .Select(h => new AutoriaDiagnosticoDto(h.IdUsuario, h.CreatedAt)).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> TieneRegistroAsync(int ordenId, string evento, CancellationToken cancellationToken = default)
        => Registros(ordenId, evento).AnyAsync(cancellationToken);

    public async Task<IReadOnlyList<RegistroTallerDto>> ConsultarRegistrosAsync(
        int ordenId, string evento, CancellationToken cancellationToken = default)
        => await Registros(ordenId, evento).OrderByDescending(a => a.IdAuditoria)
            .Select(a => new RegistroTallerDto(evento, a.ValoresAnteriores, a.ValoresNuevos, a.CreatedAt,
                a.Usuario.NombreCompleto == "" ? a.Usuario.UserName! : a.Usuario.NombreCompleto))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, string>> ObtenerNombresAsync(
        IReadOnlyCollection<string> usuarios, CancellationToken cancellationToken = default)
        => await _context.Users.AsNoTracking().Where(u => usuarios.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreCompleto == "" ? u.UserName! : u.NombreCompleto, cancellationToken);

    private IQueryable<Auditoria> Registros(int ordenId, string evento) =>
        _context.Auditorias.AsNoTracking().DelTaller(ordenId, evento);

    public void AddAuditoria(Auditoria registro) => _context.Auditorias.Add(registro);
}
