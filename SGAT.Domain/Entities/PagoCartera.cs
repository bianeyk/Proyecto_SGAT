using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Domain.Entities
{
    public class PagoCartera
    {
        public int IdPagoCartera { get; set; }

        // Null mientras la orden no tenga factura. Al facturarla, el pago se enlaza y conserva sus datos.
        public int? IdFactura { get; set; }
        public int IdCliente { get; set; }
        public int? IdOrdenServicio { get; set; }
        // Null en los pagos anteriores: su responsable está en Auditorias.
        public string? IdUsuario { get; set; }

        public decimal Abono { get; set; }
        public DateTime FechaPago { get; set; } = DateTime.Now;
        public MetodoPagoEnum MetodoPago { get; set; }
        public string? Referencia { get; set; }
        public string? Observacion { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navegacion
        public Factura? Factura { get; set; }
        public Cliente Cliente { get; set; } = null!;
        public OrdenServicio? OrdenServicio { get; set; }
        public ApplicationUser? Usuario { get; set; }
    }
}
