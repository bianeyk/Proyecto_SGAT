using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Domain.Entities
{
    public class GarantiaCliente
    {
        public int IdGarantiaCliente { get; set; }

        // La factura no es obligatoria: basta la orden entregada o la reclamación que la sustentó.
        public int? IdFacturaDetalle { get; set; }
        public int? IdGarantiaClienteAnterior { get; set; }
        public int? IdLoteProducto { get; set; }
        // Unidad dentro de la línea facturada (1 a Cantidad) cuando el lote no la identifica.
        public int? NumeroUnidad { get; set; }
        public int? IdOrdenServicioOrigen { get; set; }
        public int? IdSolicitudOrigen { get; set; } // reclamación que originó esta sustitución o la sustentó

        public DateTime FechaInicio { get; set; } = DateTime.Now;
        public int GarantiaDias { get; set; }
        public CondicionProductoEnum? Condicion { get; set; } // la del producto al entregarlo

        public DateTime FechaFinGarantia { get; set; } // columna calculada

        public EstadoGarantiaEnum Estado { get; set; } = EstadoGarantiaEnum.ACTIVA;
        public string? Observaciones { get; set; }

        // Navegacion
        public FacturaDetalle? FacturaDetalle { get; set; }
        public GarantiaCliente? GarantiaClienteAnterior { get; set; }
        public LoteProducto? LoteProducto { get; set; }
        public OrdenServicio? OrdenServicioOrigen { get; set; }
        public SolicitudGarantia? SolicitudOrigen { get; set; }
    }
}
