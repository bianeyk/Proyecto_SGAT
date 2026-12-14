using System;
using System.Collections.Generic;
using System.Text;
using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.OrdenServicio
{
    public class OrdenServicioDto
    {
        public int IdOrdenServicio { get; set; }
        public int? IdEquipo { get; set; }
        public int IdEstadoServicio { get; set; }
        public EstadoOrden EstadoOrden { get; set; }
        public int? IdEstadoEquipo { get; set; }
        public IReadOnlyList<OpcionOrdenDto> Destinos { get; set; } = [];
        public bool EsGarantia { get; set; }
        public string Version { get; set; } = "";
        public string? Observaciones { get; set; }
        public DateTime? FechaCierre { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public DateTime? FechaCierreAdministrativo { get; set; }
        // Lo que falta para el cierre administrativo de una orden ya entregada.
        public IReadOnlyList<string> PendientesCierre { get; set; } = [];
        public IReadOnlyList<FacturaOrdenDto> Facturas { get; set; } = [];
        // Reservados, instalados o ya entregados. Solo los ve quien entrega; el técnico los tiene en su ficha.
        public IReadOnlyList<Tecnico.RepuestoOrdenDto> Repuestos { get; set; } = [];
        public IReadOnlyList<Servicio.ServicioOrdenDto> Servicios { get; set; } = [];
        public int? GarantiaDias { get; set; }
        public bool CubiertaPorGarantia { get; set; }
        // Tiene trabajo o repuestos con precio y costo cero: la entrega pide confirmarlo.
        public bool ExigeMotivoSinCobro { get; set; }
        public string? EntregaSinCobro { get; set; }
        public bool AdmiteFactura { get; set; }
        public IReadOnlyList<HistorialOrdenDto> Historial { get; set; } = [];
        public string Codigo { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string Equipo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Prioridad { get; set; } = string.Empty;
        public decimal CostoTotal { get; set; } 
        // La orden se está reevaluando: el costo es el del resultado anterior.
        public bool CostoPorConfirmar { get; set; }
        // Se calculan con los pagos. Solo los ven el Administrador y el Gerente.
        public decimal Saldo { get; set; }
        public decimal Pagado { get; set; }
        public bool ConCredito { get; set; }
        public DateTime? VenceCredito { get; set; }
        public DateTime FechaIngreso { get; set; } 
        public DateTime? FechaPrometida { get; set; } 
        public string? Diagnostico { get; set; } 
        public string TecnicoAsignado { get; set; } = string.Empty;
        public string? IdTecnico { get; set; }
        public bool AdmiteReasignacion { get; set; }
        public bool AdmiteEdicion { get; set; }
        // Falso cuando la consulta un técnico que no es el responsable: los importes llegan vacíos.
        public bool CostosVisibles { get; set; } = true;

    }
}
