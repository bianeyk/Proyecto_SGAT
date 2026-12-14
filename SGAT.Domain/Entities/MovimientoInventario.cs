using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Domain.Entities
{
    public class MovimientoInventario
    {
        public int IdMovimientoInventario { get; set; }

        public int IdProducto { get; set; }
        public int? IdProveedor { get; set; }
        public int? IdLoteProducto { get; set; }
        public string? IdUsuario { get; set; }
        public int? IdOrdenServicio { get; set; }
        public int? IdFacturaDetalle { get; set; }
        public int? IdGarantiaProveedor { get; set; }

        public TipoMovimientoEnum Tipo { get; set; }
        public int Cantidad { get; set; }
        public int? StockAnterior { get; set; }
        public int? StockNuevo { get; set; }
        public decimal? CostoUnitarioAplicado { get; set; }
        public Guid? IdOperacion { get; set; }
        public int? NumeroLinea { get; set; }
        public string? Observacion { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navegacion
        public Producto Producto { get; set; } = null!;
        public Proveedor? Proveedor { get; set; }
        public LoteProducto? LoteProducto { get; set; }
        public ApplicationUser? Usuario { get; set; }
        public OrdenServicio? OrdenServicio { get; set; }
        public FacturaDetalle? FacturaDetalle { get; set; }
        public GarantiaProveedor? GarantiaProveedor { get; set; }
    }
}
