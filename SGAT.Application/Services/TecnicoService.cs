using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Application.Services
{
    public class TecnicoService : ITecnicoService
    {
        private const int EstadoDiagnosticoId = 2;
        private const int EstadoListoId = 4;

        private readonly ITecnicoRepository _tecnicoRepo;
        private readonly IFechaServidorService _fechaServidor;

        public TecnicoService(ITecnicoRepository tecnicoRepo, IFechaServidorService fechaServidor)
        {
            _tecnicoRepo = tecnicoRepo;
            _fechaServidor = fechaServidor;
        }

        public async Task<IEnumerable<OrdenTecnicoResumenDto>> ObtenerOrdenesAsync(int? estadoId = null, string? tecnicoId = null, CancellationToken cancellationToken = default)
        {
            var ordenes = await _tecnicoRepo.GetOrdenesAsync(estadoId, tecnicoId, cancellationToken);

            return ordenes.Select(o => new OrdenTecnicoResumenDto
            {
                Id = o.IdOrdenServicio,
                NumeroOrden = o.Codigo,
                Dispositivo = o.Equipo?.CategoriaDispositivo?.Nombre ?? o.Equipo?.Descripcion ?? "Sin especificar",
                Marca = o.Equipo?.Marca?.Nombre ?? "Genérica",
                Modelo = o.Equipo?.Modelo ?? "N/A",
                FallaReportada = o.DiagnosticoTecnico?.FallaReportada ?? o.Diagnostico ?? o.Observaciones,
                Estado = o.Equipo?.EstadoServicio?.Nombre ?? "Sin estado",
                EstadoValor = o.Equipo?.IdEstadoServicio ?? 0,
                FechaIngreso = o.FechaIngreso
            });
        }

        public async Task<DetalleOrdenTecnicoDto?> ObtenerDetalleOrdenAsync(int id, CancellationToken cancellationToken = default)
        {
            var o = await _tecnicoRepo.GetDetalleOrdenAsync(id, cancellationToken);
            if (o is null)
            {
                return null;
            }

            return new DetalleOrdenTecnicoDto
            {
                Id = o.IdOrdenServicio,
                NumeroOrden = o.Codigo,
                Estado = o.Equipo?.EstadoServicio?.Nombre ?? "Sin estado",
                EstadoValor = o.Equipo?.IdEstadoServicio ?? 0,
                Prioridad = o.Prioridad.ToString(),
                FechaIngreso = o.FechaIngreso,
                FechaPrometida = o.FechaPrometida,
                Observaciones = o.Observaciones,
                Cliente = new ClienteTecnicoDto
                {
                    Id = o.Equipo?.Cliente?.IdCliente ?? 0,
                    Nombre = o.Equipo?.Cliente?.Nombre ?? "No registrado",
                    NumDoc = o.Equipo?.Cliente?.NumDoc ?? string.Empty,
                    Telefono = o.Equipo?.Cliente?.Telefono ?? string.Empty,
                    Email = o.Equipo?.Cliente?.Email
                },
                Equipo = new EquipoTecnicoDto
                {
                    Id = o.Equipo?.IdEquipo ?? 0,
                    Categoria = o.Equipo?.CategoriaDispositivo?.Nombre ?? "Sin categoría",
                    Marca = o.Equipo?.Marca?.Nombre ?? "Genérica",
                    Modelo = o.Equipo?.Modelo ?? string.Empty,
                    Serial = o.Equipo?.Serial,
                    Descripcion = o.Equipo?.Descripcion
                },
                DiagnosticoActual = MapearDiagnostico(o.DiagnosticoTecnico),
                HistorialNotas = ConstruirHistorialUnificado(o)
            };
        }

        public async Task<bool> IniciarDiagnosticoAsync(IniciarDiagnosticoDto dto, CancellationToken cancellationToken = default)
        {
            var orden = await _tecnicoRepo.GetOrdenParaActualizacionAsync(dto.OrdenId, cancellationToken);
            if (!EsOrdenEditable(orden))
            {
                return false;
            }

            var ahoraServidor = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
            var tecnicoId = string.IsNullOrWhiteSpace(dto.TecnicoId) ? orden!.IdUsuarioCrea : dto.TecnicoId;
            await CrearOActualizarInicioDiagnosticoAsync(orden!, dto, tecnicoId, ahoraServidor, cancellationToken);

            orden!.Equipo.IdEstadoServicio = EstadoDiagnosticoId;

            var notaTexto = "Diagnóstico técnico iniciado.";
            await RegistrarSeguimientoAsync(orden, tecnicoId, notaTexto, ahoraServidor, cancellationToken);

            return await _tecnicoRepo.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> RegistrarDiagnosticoAsync(RegistrarDiagnosticoDto dto, string? usuarioId = null, CancellationToken cancellationToken = default)
        {
            var orden = await _tecnicoRepo.GetOrdenParaActualizacionAsync(dto.OrdenId, cancellationToken);
            if (!EsOrdenEditable(orden))
            {
                return false;
            }

            var nombreEstado = await _tecnicoRepo.GetNombreEstadoAsync(dto.NuevoEstado, cancellationToken);
            if (string.IsNullOrWhiteSpace(nombreEstado))
            {
                return false;
            }

            var ahoraServidor = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
            var tecnicoId = ResolverUsuarioResponsable(orden!, usuarioId);
            await GuardarDiagnosticoAsync(orden!, dto, tecnicoId, ahoraServidor, cancellationToken);

            orden!.Equipo.IdEstadoServicio = dto.NuevoEstado;
            orden.Diagnostico = dto.DiagnosticoDetallado;
            if (dto.NuevoEstado == EstadoListoId)
            {
                orden.FechaCierre = ahoraServidor < orden.FechaIngreso ? orden.FechaIngreso : ahoraServidor;
            }

            var notaTexto = $"Diagnóstico actualizado: {dto.DiagnosticoDetallado}. Nuevo estado: {nombreEstado}. Requiere repuestos: {(dto.RequiereRepuestos ? "Sí" : "No")}.";
            await RegistrarSeguimientoAsync(orden, tecnicoId, notaTexto, ahoraServidor, cancellationToken);

            return await _tecnicoRepo.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> AgregarNotaBitacoraAsync(AgregarNotaBitacoraDto dto, string? usuarioId = null, CancellationToken cancellationToken = default)
        {
            var orden = await _tecnicoRepo.GetOrdenParaActualizacionAsync(dto.OrdenId, cancellationToken);
            if (!EsOrdenEditable(orden))
            {
                return false;
            }

            var ahoraServidor = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
            var tecnicoId = ResolverUsuarioResponsable(orden!, usuarioId);
            await RegistrarSeguimientoAsync(orden!, tecnicoId, dto.Nota, ahoraServidor, cancellationToken);

            return await _tecnicoRepo.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> FinalizarReparacionAsync(FinalizarReparacionDto dto, string? usuarioId = null, CancellationToken cancellationToken = default)
        {
            var orden = await _tecnicoRepo.GetOrdenParaActualizacionAsync(dto.OrdenId, cancellationToken);
            if (!EsOrdenEditable(orden))
            {
                return false;
            }

            var ahoraServidor = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
            var tecnicoId = ResolverUsuarioResponsable(orden!, usuarioId);
            await GuardarCierreDiagnosticoAsync(orden!, dto, tecnicoId, ahoraServidor, cancellationToken);

            orden!.Equipo.IdEstadoServicio = EstadoListoId;
            orden.CostoTotal = dto.CostoFinal;
            orden.FechaCierre = ahoraServidor < orden.FechaIngreso ? orden.FechaIngreso : ahoraServidor;

            var notaTexto = $"Reparación finalizada con éxito. Solución: {dto.SolucionAplicada}. Costo total: {dto.CostoFinal:N2}.";
            await RegistrarSeguimientoAsync(orden, tecnicoId, notaTexto, ahoraServidor, cancellationToken);

            return await _tecnicoRepo.SaveChangesAsync(cancellationToken);
        }

        private static bool EsOrdenEditable(OrdenServicio? orden)
        {
            return orden is not null && orden.Equipo is not null && orden.Equipo.EstadoServicio?.Nombre is not ("CANCELADO" or "ENTREGADO");
        }

        private static string ResolverUsuarioResponsable(OrdenServicio orden, string? usuarioId)
        {
            if (!string.IsNullOrWhiteSpace(usuarioId))
            {
                return usuarioId;
            }

            return orden.DiagnosticoTecnico?.TecnicoId ?? orden.IdUsuarioCrea;
        }

        private async Task CrearOActualizarInicioDiagnosticoAsync(OrdenServicio orden, IniciarDiagnosticoDto dto, string tecnicoId, DateTime ahoraServidor, CancellationToken cancellationToken)
        {
            if (orden.DiagnosticoTecnico is null)
            {
                var fechaInicio = ahoraServidor < orden.FechaIngreso ? orden.FechaIngreso : ahoraServidor;
                await _tecnicoRepo.AddDiagnosticoAsync(new DiagnosticoTecnico
                {
                    OrdenId = dto.OrdenId,
                    TecnicoId = tecnicoId,
                    FallaReportada = dto.FallaReportada ?? orden.Diagnostico ?? orden.Observaciones,
                    DiagnosticoDetallado = "Inicio de diagnóstico técnico.",
                    FechaInicio = fechaInicio
                }, cancellationToken);
                return;
            }

            orden.DiagnosticoTecnico.TecnicoId = tecnicoId;
            if (!string.IsNullOrWhiteSpace(dto.FallaReportada))
            {
                orden.DiagnosticoTecnico.FallaReportada = dto.FallaReportada;
            }
        }

        private async Task GuardarDiagnosticoAsync(OrdenServicio orden, RegistrarDiagnosticoDto dto, string tecnicoId, DateTime ahoraServidor, CancellationToken cancellationToken)
        {
            if (orden.DiagnosticoTecnico is null)
            {
                var fechaInicio = ahoraServidor < orden.FechaIngreso ? orden.FechaIngreso : ahoraServidor;
                await _tecnicoRepo.AddDiagnosticoAsync(new DiagnosticoTecnico
                {
                    OrdenId = dto.OrdenId,
                    TecnicoId = tecnicoId,
                    FallaReportada = orden.Diagnostico ?? orden.Observaciones,
                    DiagnosticoDetallado = dto.DiagnosticoDetallado,
                    RequiereRepuestos = dto.RequiereRepuestos,
                    RepuestosSugeridos = dto.RepuestosSugeridos,
                    CostoManoDeObra = dto.CostoManoDeObra,
                    CostoTotalEstimado = dto.CostoManoDeObra,
                    FechaInicio = fechaInicio
                }, cancellationToken);
                return;
            }

            orden.DiagnosticoTecnico.DiagnosticoDetallado = dto.DiagnosticoDetallado;
            orden.DiagnosticoTecnico.RequiereRepuestos = dto.RequiereRepuestos;
            orden.DiagnosticoTecnico.RepuestosSugeridos = dto.RepuestosSugeridos;
            orden.DiagnosticoTecnico.CostoManoDeObra = dto.CostoManoDeObra;
            orden.DiagnosticoTecnico.CostoTotalEstimado = dto.CostoManoDeObra;
        }

        private async Task GuardarCierreDiagnosticoAsync(OrdenServicio orden, FinalizarReparacionDto dto, string tecnicoId, DateTime ahoraServidor, CancellationToken cancellationToken)
        {
            if (orden.DiagnosticoTecnico is null)
            {
                var fecha = ahoraServidor < orden.FechaIngreso ? orden.FechaIngreso : ahoraServidor;
                await _tecnicoRepo.AddDiagnosticoAsync(new DiagnosticoTecnico
                {
                    OrdenId = dto.OrdenId,
                    TecnicoId = tecnicoId,
                    FallaReportada = orden.Diagnostico ?? orden.Observaciones,
                    DiagnosticoDetallado = orden.Diagnostico ?? "Reparación finalizada.",
                    SolucionAplicada = dto.SolucionAplicada,
                    CostoTotalEstimado = dto.CostoFinal,
                    FechaInicio = fecha,
                    FechaFinalizacion = fecha
                }, cancellationToken);
                return;
            }

            orden.DiagnosticoTecnico.SolucionAplicada = dto.SolucionAplicada;
            orden.DiagnosticoTecnico.FechaFinalizacion = ahoraServidor < orden.DiagnosticoTecnico.FechaInicio
                ? orden.DiagnosticoTecnico.FechaInicio
                : ahoraServidor;
            orden.DiagnosticoTecnico.CostoTotalEstimado = dto.CostoFinal;
        }

        private async Task RegistrarSeguimientoAsync(OrdenServicio orden, string usuarioId, string notaTexto, DateTime ahoraServidor, CancellationToken cancellationToken)
        {
            var notaBitacora = notaTexto.Length > 1000 ? notaTexto[..1000] : notaTexto;

            await _tecnicoRepo.AddBitacoraAsync(new BitacoraTecnica
            {
                OrdenId = orden.IdOrdenServicio,
                Nota = notaBitacora,
                FechaRegistro = ahoraServidor
            }, cancellationToken);

            await _tecnicoRepo.AddHistorialAsync(new HistorialServicio
            {
                IdOrdenServicio = orden.IdOrdenServicio,
                IdEstadoServicio = orden.Equipo.IdEstadoServicio,
                IdUsuario = usuarioId,
                Comentario = notaTexto,
                CreatedAt = ahoraServidor
            }, cancellationToken);
        }

        private static DiagnosticoTecnicoDetalleDto? MapearDiagnostico(DiagnosticoTecnico? diagnostico)
        {
            if (diagnostico is null)
            {
                return null;
            }

            return new DiagnosticoTecnicoDetalleDto
            {
                Id = diagnostico.Id,
                FallaReportada = diagnostico.FallaReportada,
                DiagnosticoDetallado = diagnostico.DiagnosticoDetallado,
                SolucionAplicada = diagnostico.SolucionAplicada,
                RequiereRepuestos = diagnostico.RequiereRepuestos,
                RepuestosSugeridos = diagnostico.RepuestosSugeridos,
                CostoManoDeObra = diagnostico.CostoManoDeObra,
                CostoTotalEstimado = diagnostico.CostoTotalEstimado,
                FechaInicio = diagnostico.FechaInicio,
                FechaFinalizacion = diagnostico.FechaFinalizacion,
                TecnicoId = diagnostico.TecnicoId,
                TecnicoNombre = diagnostico.Tecnico?.NombreCompleto ?? diagnostico.Tecnico?.UserName ?? "Técnico Asignado"
            };
        }

        private static List<BitacoraTecnicaItemDto> ConstruirHistorialUnificado(OrdenServicio orden)
        {
            var notasBitacora = orden.Bitacoras.Select(b => new BitacoraTecnicaItemDto
            {
                Id = b.Id,
                Nota = b.Nota,
                FechaRegistro = b.FechaRegistro
            });

            var notasHistorial = orden.HistorialesServicio
                .Where(h => !string.IsNullOrWhiteSpace(h.Comentario))
                .Select(h => new BitacoraTecnicaItemDto
                {
                    Id = h.IdHistorialServicio,
                    Nota = $"[{h.EstadoServicio?.Nombre ?? "Estado"}]: {h.Comentario}",
                    FechaRegistro = h.CreatedAt
                });

            return notasBitacora
                .Concat(notasHistorial)
                .GroupBy(n => n.Nota)
                .Select(g => g.OrderByDescending(x => x.FechaRegistro).First())
                .OrderByDescending(b => b.FechaRegistro)
                .ToList();
        }
    }
}
