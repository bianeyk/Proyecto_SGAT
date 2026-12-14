using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class OrdenServicioConfiguration : IEntityTypeConfiguration<OrdenServicio>
    {
        public void Configure(EntityTypeBuilder<OrdenServicio> builder)
        {
            builder.HasKey(o => o.IdOrdenServicio);

            builder.Property(o => o.IdUsuarioCrea).HasMaxLength(450).IsRequired();
            builder.Property(o => o.Codigo).HasMaxLength(100).IsRequired();
            builder.HasIndex(o => o.Codigo).IsUnique();
            builder.Property(o => o.Diagnostico).HasColumnType("varchar(max)");
            builder.Property(o => o.CostoTotal).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.Abono).HasColumnType("decimal(18,2)").HasDefaultValue(0);
            builder.Property(o => o.Prioridad)
                .HasConversion<string>()
                .HasMaxLength(10)
                .HasSentinel(PrioridadEnum.MEDIA)
                .HasDefaultValue(PrioridadEnum.MEDIA);

            builder.Property(o => o.EstadoOrden)
                .HasConversion<int>()
                .HasDefaultValue(EstadoOrden.PendienteRevision);

            builder.Property(o => o.FechaIngreso).HasDefaultValueSql("GETDATE()");
            builder.Property(o => o.Observaciones).HasColumnType("varchar(max)");
            builder.Property(o => o.TipoAtencion).HasConversion<string>().HasMaxLength(20);
            builder.Property(o => o.CoberturaGarantia).HasConversion<string>().HasMaxLength(10);
            builder.Property(o => o.MotivoDecisionCobertura).HasMaxLength(255);
            builder.Property(o => o.IdUsuarioDecisionCobertura).HasMaxLength(450);
            builder.Property(o => o.FechaDecisionCobertura).HasColumnType("datetime2");
            builder.Property(o => o.FechaInicioSuspension).HasColumnType("datetime2");
            builder.Property(o => o.FechaFinSuspension).HasColumnType("datetime2");
            builder.Property(o => o.FechaEntrega).HasColumnType("datetime2");
            builder.Property(o => o.FechaCierreAdministrativo).HasColumnType("datetime2");
            builder.Property(o => o.CostoManoObraInterna).HasPrecision(18, 2);
            builder.Property(o => o.CostoServicioExterno).HasPrecision(18, 2);
            builder.Property(o => o.OtrosCostosGarantia).HasPrecision(18, 2);
            builder.Property(o => o.ValorCredito).HasPrecision(18, 2);
            builder.Property(o => o.FechaVencimientoCredito).HasColumnType("date");
            builder.Property(o => o.FechaAutorizacionCredito).HasColumnType("datetime2");
            builder.Property(o => o.IdUsuarioAutorizaCredito).HasMaxLength(450);
            builder.Property(o => o.ObservacionesCredito).HasMaxLength(500);
            builder.Property(o => o.Version).IsRowVersion();

            // Una sola orden sin cierre administrativo por equipo.
            builder.HasIndex(o => o.IdEquipo);
            builder.HasIndex(o => o.IdEquipo, "UX_OrdenesServicio_EquipoActiva").IsUnique()
                .HasFilter("[IdEquipo] IS NOT NULL AND [FechaCierreAdministrativo] IS NULL");

            builder.HasOne(o => o.Equipo)
                .WithMany(e => e.OrdenesServicio)
                .HasForeignKey(o => o.IdEquipo)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(o => o.UsuarioCrea)
                .WithMany(u => u.OrdenesCreadas)
                .HasForeignKey(o => o.IdUsuarioCrea)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(o => o.EstadoServicio)
                .WithMany(e => e.OrdenesServicio)
                .HasForeignKey(o => o.IdEstadoServicio)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(o => o.GarantiaCliente).WithMany()
                .HasForeignKey(o => o.IdGarantiaCliente).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(o => o.UsuarioDecisionCobertura).WithMany()
                .HasForeignKey(o => o.IdUsuarioDecisionCobertura).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(o => o.UsuarioAutorizaCredito).WithMany()
                .HasForeignKey(o => o.IdUsuarioAutorizaCredito).OnDelete(DeleteBehavior.NoAction);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_OrdenServicio_Prioridad", "[Prioridad] IN ('BAJA','MEDIA','ALTA')");
                t.HasCheckConstraint("CK_OrdenServicio_GarantiaDias", "[GarantiaDias] BETWEEN 1 AND 3650");
                t.HasCheckConstraint("CK_OrdenServicio_TipoAtencion",
                    "[TipoAtencion] IN ('SERVICIO_NORMAL','GARANTIA_PRODUCTO','GARANTIA_SERVICIO')");
                t.HasCheckConstraint("CK_OrdenServicio_Equipo",
                    "[IdEquipo] IS NOT NULL OR ([TipoAtencion] IS NOT NULL AND [TipoAtencion] = 'GARANTIA_PRODUCTO')");
                t.HasCheckConstraint("CK_OrdenServicio_Cobertura", "[CoberturaGarantia] IN ('PENDIENTE','APROBADA','RECHAZADA')");
                t.HasCheckConstraint("CK_OrdenServicio_Suspension",
                    "[FechaFinSuspension] IS NULL OR ([FechaInicioSuspension] IS NOT NULL " +
                    "AND [FechaFinSuspension] >= [FechaInicioSuspension])");
                t.HasCheckConstraint("CK_OrdenServicio_CierreAdministrativo",
                    "[FechaCierreAdministrativo] IS NULL OR ([FechaEntrega] IS NOT NULL " +
                    "AND [FechaCierreAdministrativo] >= [FechaEntrega])");
                t.HasCheckConstraint("CK_OrdenServicio_Credito",
                    "([ValorCredito] IS NULL AND [FechaVencimientoCredito] IS NULL AND [FechaAutorizacionCredito] IS NULL " +
                    "AND [IdUsuarioAutorizaCredito] IS NULL AND [ObservacionesCredito] IS NULL) " +
                    "OR ([ValorCredito] > 0 AND [ValorCredito] IS NOT NULL AND [FechaVencimientoCredito] IS NOT NULL " +
                    "AND [FechaAutorizacionCredito] IS NOT NULL AND [IdUsuarioAutorizaCredito] IS NOT NULL " +
                    "AND [FechaVencimientoCredito] >= CONVERT(date, [FechaAutorizacionCredito]))");
                t.HasCheckConstraint("CK_OrdenServicio_CostosGarantia",
                    "[CostoManoObraInterna] >= 0 AND [CostoServicioExterno] >= 0 AND [OtrosCostosGarantia] >= 0");
            });
        }
    }
}
