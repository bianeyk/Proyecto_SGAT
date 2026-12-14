using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class SolicitudGarantiaConfiguration : IEntityTypeConfiguration<SolicitudGarantia>
    {
        public void Configure(EntityTypeBuilder<SolicitudGarantia> builder)
        {
            builder.HasKey(s => s.IdSolicitudGarantia);

            builder.Property(s => s.Codigo).HasMaxLength(40).IsUnicode(false).IsRequired();
            builder.Property(s => s.Estado).HasConversion<string>().HasMaxLength(15).IsUnicode(false);
            builder.Property(s => s.Decision).HasConversion<string>().HasMaxLength(10).IsUnicode(false);
            builder.Property(s => s.TipoSoporte).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
            builder.Property(s => s.ReferenciaSoporte).HasMaxLength(100);
            builder.Property(s => s.FallaReportada).HasMaxLength(1000).IsRequired();
            builder.Property(s => s.EstadoFisico).HasMaxLength(500);
            builder.Property(s => s.Accesorios).HasMaxLength(500);
            builder.Property(s => s.Causa).HasMaxLength(1000);
            builder.Property(s => s.Hallazgos).HasMaxLength(2000);
            builder.Property(s => s.Recomendacion).HasMaxLength(1000);
            builder.Property(s => s.MotivoDecision).HasMaxLength(255);
            builder.Property(s => s.IdUsuarioRecibe).HasMaxLength(450).IsRequired();
            builder.Property(s => s.IdTecnico).HasMaxLength(450);
            builder.Property(s => s.IdUsuarioDiagnostico).HasMaxLength(450);
            builder.Property(s => s.IdUsuarioDecision).HasMaxLength(450);
            builder.Property(s => s.CostoManoObraInterna).HasPrecision(18, 2);
            builder.Property(s => s.CostoServicioExterno).HasPrecision(18, 2);
            builder.Property(s => s.OtrosCostos).HasPrecision(18, 2);
            builder.Property(s => s.Version).IsRowVersion();

            builder.HasIndex(s => s.Codigo).IsUnique();
            // Una sola reclamación abierta por cobertura; las cerradas se conservan.
            builder.HasIndex(s => s.IdGarantiaCliente);
            builder.HasIndex(s => s.IdGarantiaCliente, "UX_SolicitudesGarantia_CoberturaAbierta")
                .IsUnique().HasFilter("[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NOT NULL");
            // Y una sola abierta por línea facturada o por orden mientras no tenga garantía.
            builder.HasIndex(s => s.IdFacturaDetalle);
            builder.HasIndex(s => s.IdFacturaDetalle, "UX_SolicitudesGarantia_LineaSinGarantia")
                .IsUnique().HasFilter("[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NULL AND [IdFacturaDetalle] IS NOT NULL");
            builder.HasIndex(s => s.IdOrdenServicioOrigen);
            builder.HasIndex(s => s.IdOrdenServicioOrigen, "UX_SolicitudesGarantia_OrdenSinGarantia")
                .IsUnique().HasFilter("[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NULL AND [IdOrdenServicioOrigen] IS NOT NULL");
            builder.HasIndex(s => s.IdOrdenServicio).IsUnique()
                .HasFilter("[IdOrdenServicio] IS NOT NULL");
            builder.HasIndex(s => new { s.IdTecnico, s.Estado });

            builder.HasOne(s => s.FacturaDetalle).WithMany()
                .HasForeignKey(s => s.IdFacturaDetalle).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.Cliente).WithMany()
                .HasForeignKey(s => s.IdCliente).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.OrdenServicioOrigen).WithMany()
                .HasForeignKey(s => s.IdOrdenServicioOrigen).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.GarantiaCliente).WithMany()
                .HasForeignKey(s => s.IdGarantiaCliente).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.Equipo).WithMany()
                .HasForeignKey(s => s.IdEquipo).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.OrdenServicio).WithMany()
                .HasForeignKey(s => s.IdOrdenServicio).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.UsuarioRecibe).WithMany()
                .HasForeignKey(s => s.IdUsuarioRecibe).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.Tecnico).WithMany()
                .HasForeignKey(s => s.IdTecnico).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.UsuarioDiagnostico).WithMany()
                .HasForeignKey(s => s.IdUsuarioDiagnostico).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(s => s.UsuarioDecision).WithMany()
                .HasForeignKey(s => s.IdUsuarioDecision).OnDelete(DeleteBehavior.NoAction);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SolicitudGarantia_Estado",
                    "[Estado] IN ('RECIBIDA','EN_EVALUACION','EN_GESTION','LISTA_ENTREGA','CERRADA')");
                t.HasCheckConstraint("CK_SolicitudGarantia_Decision",
                    "[Decision] IN ('PENDIENTE','APROBADA','RECHAZADA')");
                t.HasCheckConstraint("CK_SolicitudGarantia_Origen",
                    "[IdGarantiaCliente] IS NOT NULL OR [IdFacturaDetalle] IS NOT NULL OR [IdOrdenServicioOrigen] IS NOT NULL " +
                    "OR ([IdCliente] IS NOT NULL AND [TipoSoporte] IS NOT NULL AND [ReferenciaSoporte] IS NOT NULL)");
                t.HasCheckConstraint("CK_SolicitudGarantia_TipoSoporte",
                    "[TipoSoporte] IN ('FACTURA','COMPROBANTE_PAGO','ACTA_ENTREGA','CONTRATO','OTRO_DOCUMENTO')");
                t.HasCheckConstraint("CK_SolicitudGarantia_AprobadaConGarantia",
                    "[Decision] <> 'APROBADA' OR [IdGarantiaCliente] IS NOT NULL");
                t.HasCheckConstraint("CK_SolicitudGarantia_DatosDecision",
                    "[Decision] = 'PENDIENTE' OR ([MotivoDecision] IS NOT NULL " +
                    "AND [IdUsuarioDecision] IS NOT NULL AND [FechaDecision] IS NOT NULL)");
                t.HasCheckConstraint("CK_SolicitudGarantia_Cierre",
                    "[Estado] <> 'CERRADA' OR ([Decision] <> 'PENDIENTE' " +
                    "AND [FechaEntrega] IS NOT NULL AND [FechaCierre] IS NOT NULL)");
                t.HasCheckConstraint("CK_SolicitudGarantia_Suspension",
                    "[FechaFinSuspension] IS NULL OR ([FechaInicioSuspension] IS NOT NULL " +
                    "AND [FechaFinSuspension] >= [FechaInicioSuspension])");
                t.HasCheckConstraint("CK_SolicitudGarantia_Costos",
                    "[CostoManoObraInterna] >= 0 AND [CostoServicioExterno] >= 0 AND [OtrosCostos] >= 0");
            });
        }
    }
}
