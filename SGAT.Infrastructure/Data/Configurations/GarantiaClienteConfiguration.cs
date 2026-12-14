using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class GarantiaClienteConfiguration : IEntityTypeConfiguration<GarantiaCliente>
    {
        public void Configure(EntityTypeBuilder<GarantiaCliente> builder)
        {
            builder.HasKey(g => g.IdGarantiaCliente);

            builder.Property(g => g.FechaInicio).HasDefaultValueSql("GETDATE()");
            builder.Property(g => g.GarantiaDias).IsRequired();

            builder.Property(g => g.FechaFinGarantia)
                .HasComputedColumnSql("DATEADD(DAY, [GarantiaDias], [FechaInicio])", stored: false)
                .ValueGeneratedOnAddOrUpdate();

            builder.Property(g => g.Estado)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(EstadoGarantiaEnum.ACTIVA);
            builder.Property(g => g.Observaciones).HasMaxLength(255);
            builder.Property(g => g.Condicion).HasConversion<string>().HasMaxLength(20);

            builder.HasOne(g => g.FacturaDetalle)
                .WithMany(f => f.GarantiasCliente)
                .HasForeignKey(g => g.IdFacturaDetalle)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(g => g.GarantiaClienteAnterior).WithMany()
                .HasForeignKey(g => g.IdGarantiaClienteAnterior).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.LoteProducto).WithMany()
                .HasForeignKey(g => g.IdLoteProducto).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.OrdenServicioOrigen).WithMany()
                .HasForeignKey(g => g.IdOrdenServicioOrigen).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.SolicitudOrigen).WithMany()
                .HasForeignKey(g => g.IdSolicitudOrigen).OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(g => g.IdGarantiaClienteAnterior).IsUnique()
                .HasFilter("[IdGarantiaClienteAnterior] IS NOT NULL");

            // Una cobertura original por unidad vendida. Las sustituciones quedan fuera.
            builder.HasIndex(g => g.IdFacturaDetalle);
            builder.HasIndex(g => new { g.IdFacturaDetalle, g.IdLoteProducto }, "UX_GarantiasCliente_UnidadLote").IsUnique()
                .HasFilter("[IdFacturaDetalle] IS NOT NULL AND [IdLoteProducto] IS NOT NULL AND [NumeroUnidad] IS NULL AND [IdGarantiaClienteAnterior] IS NULL");
            builder.HasIndex(g => new { g.IdFacturaDetalle, g.NumeroUnidad }, "UX_GarantiasCliente_UnidadNumero").IsUnique()
                .HasFilter("[NumeroUnidad] IS NOT NULL AND [IdGarantiaClienteAnterior] IS NULL");

            // Una garantía general por orden y una por cada unidad entregada en ella, con factura o sin ella.
            builder.HasIndex(g => g.IdOrdenServicioOrigen);
            builder.HasIndex(g => g.IdOrdenServicioOrigen, "UX_GarantiasCliente_ServicioOrden").IsUnique()
                .HasFilter("[IdOrdenServicioOrigen] IS NOT NULL AND [IdLoteProducto] IS NULL AND [NumeroUnidad] IS NULL " +
                    "AND [IdGarantiaClienteAnterior] IS NULL AND [Estado] <> 'ANULADA'");
            builder.HasIndex(g => new { g.IdOrdenServicioOrigen, g.IdLoteProducto }, "UX_GarantiasCliente_UnidadOrden").IsUnique()
                .HasFilter("[IdOrdenServicioOrigen] IS NOT NULL AND [IdLoteProducto] IS NOT NULL " +
                    "AND [IdGarantiaClienteAnterior] IS NULL AND [Estado] <> 'ANULADA'");

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_GarantiaCliente_Origen",
                    "[IdFacturaDetalle] IS NOT NULL OR [IdOrdenServicioOrigen] IS NOT NULL OR [IdSolicitudOrigen] IS NOT NULL");
                t.HasCheckConstraint("CK_GarantiaCliente_Condicion", "[Condicion] IN ('NUEVO','USADO','REMANUFACTURADO')");
                t.HasCheckConstraint("CK_GarantiaCliente_Estado",
                    "[Estado] IN ('ACTIVA','VENCIDA','ANULADA','PROCESO','SUSTITUIDA')");
                t.HasCheckConstraint("CK_GarantiaCliente_NumeroUnidad", "[NumeroUnidad] > 0");
                t.HasCheckConstraint("CK_GarantiaCliente_Anterior",
                    "[IdGarantiaClienteAnterior] <> [IdGarantiaCliente]");
            });
        }
    }
}
