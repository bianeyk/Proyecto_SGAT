using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class GarantiaProveedorConfiguration : IEntityTypeConfiguration<GarantiaProveedor>
    {
        public void Configure(EntityTypeBuilder<GarantiaProveedor> builder)
        {
            builder.HasKey(g => g.IdGarantiaProveedor);

            builder.Property(g => g.Estado).HasConversion<string>().HasMaxLength(20);
            builder.Property(g => g.Origen).HasConversion<string>().HasMaxLength(10);
            builder.Property(g => g.TipoResolucion).HasConversion<string>().HasMaxLength(20);
            builder.Property(g => g.DestinoFisico).HasConversion<string>().HasMaxLength(24);
            builder.Property(g => g.Observacion).HasMaxLength(255);
            builder.Property(g => g.MotivoReclamo).HasMaxLength(255);
            builder.Property(g => g.JustificacionDeteccionRetrospectiva).HasMaxLength(255);
            builder.Property(g => g.ReferenciaDocumentoCompensacion).HasMaxLength(100);
            builder.Property(g => g.IdUsuarioRegistro).HasMaxLength(450);
            builder.Property(g => g.IdUsuarioEnvio).HasMaxLength(450);
            builder.Property(g => g.IdUsuarioCierre).HasMaxLength(450);
            builder.Property(g => g.CostoEnvio).HasPrecision(18, 2);
            builder.Property(g => g.CostoRetorno).HasPrecision(18, 2);
            builder.Property(g => g.ValorRecuperado).HasPrecision(18, 2);
            builder.Property(g => g.Version).IsRowVersion();

            // Verificar reclamos abiertos históricos duplicados antes de aplicar el índice.
            builder.HasIndex(g => g.IdLoteProducto, "IX_GarantiasProveedor_LoteAbierto")
                .IsUnique().HasFilter("[Estado] IN ('PENDIENTE_ENVIO','ENVIADO','EN_PROCESO')");
            builder.HasIndex(g => new { g.IdProveedor, g.ReferenciaEnvio });

            builder.HasOne(g => g.LoteProducto)
                .WithMany(l => l.GarantiasProveedor)
                .HasForeignKey(g => g.IdLoteProducto)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(g => g.Proveedor)
                .WithMany(p => p.GarantiasProveedor)
                .HasForeignKey(g => g.IdProveedor)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(g => g.LoteProductoReemplazo).WithMany()
                .HasForeignKey(g => g.IdLoteProductoReemplazo).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.GarantiaCliente).WithMany()
                .HasForeignKey(g => g.IdGarantiaCliente).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.OrdenServicio).WithMany()
                .HasForeignKey(g => g.IdOrdenServicio).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.SolicitudGarantia).WithMany()
                .HasForeignKey(g => g.IdSolicitudGarantia).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.UsuarioRegistro).WithMany()
                .HasForeignKey(g => g.IdUsuarioRegistro).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.UsuarioEnvio).WithMany()
                .HasForeignKey(g => g.IdUsuarioEnvio).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(g => g.UsuarioCierre).WithMany()
                .HasForeignKey(g => g.IdUsuarioCierre).OnDelete(DeleteBehavior.NoAction);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_GarantiaProveedor_Estado",
                    "[Estado] IN ('PENDIENTE_ENVIO','ENVIADO','EN_PROCESO','RESUELTO','RECHAZADO','ANULADA')");
                t.HasCheckConstraint("CK_GarantiaProveedor_Origen", "[Origen] IN ('BODEGA','CLIENTE')");
                t.HasCheckConstraint("CK_GarantiaProveedor_TipoResolucion",
                    "[TipoResolucion] IN ('CAMBIO_FISICO','REPARACION','NOTA_CREDITO','DEVOLUCION_DINERO','RECHAZO')");
                t.HasCheckConstraint("CK_GarantiaProveedor_DestinoFisico",
                    "[DestinoFisico] IN ('RETORNO_LOCAL','DEVOLUCION_CLIENTE','RETENCION_PROVEEDOR','BAJA_DEFINITIVA')");
                t.HasCheckConstraint("CK_GarantiaProveedor_Cantidad", "[Cantidad] = 1");
                t.HasCheckConstraint("CK_GarantiaProveedor_LoteReemplazo", "[IdLoteProductoReemplazo] <> [IdLoteProducto]");
                t.HasCheckConstraint("CK_GarantiaProveedor_Costos",
                    "[CostoEnvio] >= 0 AND [CostoRetorno] >= 0 AND [ValorRecuperado] >= 0");
            });
        }
    }
}
