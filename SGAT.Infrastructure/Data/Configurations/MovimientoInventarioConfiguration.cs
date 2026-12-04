using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
    {
        public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
        {
            builder.HasKey(m => m.IdMovimientoInventario);

            builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(m => m.Cantidad).HasColumnType("int");
            builder.Property(m => m.StockAnterior).HasColumnType("int");
            builder.Property(m => m.StockNuevo).HasColumnType("int");
            builder.Property(m => m.Observacion).HasMaxLength(255);
            builder.Property(m => m.CreatedAt).HasDefaultValueSql("GETDATE()");
            builder.Property(m => m.IdUsuario).HasMaxLength(450);
            builder.Property(m => m.CostoUnitarioAplicado).HasPrecision(18, 2);

            builder.HasIndex(m => new { m.IdOperacion, m.NumeroLinea }).IsUnique()
                .HasFilter("[IdOperacion] IS NOT NULL AND [NumeroLinea] IS NOT NULL");
            builder.HasIndex(m => new { m.IdLoteProducto, m.CreatedAt, m.IdMovimientoInventario });

            builder.HasOne(m => m.Producto)
                .WithMany(p => p.Movimientos)
                .HasForeignKey(m => m.IdProducto)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(m => m.Proveedor)
                .WithMany(p => p.Movimientos)
                .HasForeignKey(m => m.IdProveedor)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(m => m.LoteProducto).WithMany().HasForeignKey(m => m.IdLoteProducto)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(m => m.Usuario).WithMany().HasForeignKey(m => m.IdUsuario)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(m => m.OrdenServicio).WithMany().HasForeignKey(m => m.IdOrdenServicio)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(m => m.FacturaDetalle).WithMany().HasForeignKey(m => m.IdFacturaDetalle)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(m => m.GarantiaProveedor).WithMany().HasForeignKey(m => m.IdGarantiaProveedor)
                .OnDelete(DeleteBehavior.NoAction);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_MovimientoInventario_Cantidad", "[Cantidad] > 0");
                t.HasCheckConstraint("CK_MovimientoInventario_StockAnterior", "[StockAnterior] >= 0");
                t.HasCheckConstraint("CK_MovimientoInventario_StockNuevo", "[StockNuevo] >= 0");
                t.HasCheckConstraint(
                    "CK_MovimientoInventario_Tipo",
                    "[Tipo] IN ('COMPRA','VENTA','RESERVA','LIBERACION_RESERVA','INGRESO_PROPIO'," +
                    "'CONSUMO_SERVICIO','BLOQUEO_DEFECTO','SALIDA_GARANTIA_PROVEEDOR','ENTRADA_GARANTIA_PROVEEDOR'," +
                    "'RECUPERACION_PRODUCTO','SALIDA_REEMPLAZO_CLIENTE','BAJA_PRODUCTO','DEVOLUCION_VENTA'," +
                    "'AJUSTE_ENTRADA','AJUSTE_SALIDA')");
                t.HasCheckConstraint("CK_MovimientoInventario_CostoUnitarioAplicado", "[CostoUnitarioAplicado] >= 0");
                t.HasCheckConstraint("CK_MovimientoInventario_Operacion",
                    "([IdOperacion] IS NULL AND [NumeroLinea] IS NULL) OR " +
                    "([IdOperacion] IS NOT NULL AND [NumeroLinea] IS NOT NULL AND [NumeroLinea] > 0)");
            });
        }
    }
}
