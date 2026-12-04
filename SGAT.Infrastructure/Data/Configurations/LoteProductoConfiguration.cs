using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class LoteProductoConfiguration : IEntityTypeConfiguration<LoteProducto>
    {
        public void Configure(EntityTypeBuilder<LoteProducto> builder)
        {
            builder.HasKey(l => l.IdLoteProducto);

            builder.Property(l => l.NumeroLote).HasMaxLength(100).IsRequired();
            builder.Property(l => l.Serial).HasMaxLength(150);
            builder.Property(l => l.SerialFabricante).HasMaxLength(150);
            builder.Property(l => l.Estado).HasConversion<string>().HasMaxLength(24);
            builder.Property(l => l.Propiedad).HasConversion<string>().HasMaxLength(16);
            builder.Property(l => l.Custodia).HasConversion<string>().HasMaxLength(24);
            builder.Property(l => l.EsIndividualizado).HasDefaultValue(false);
            builder.Property(l => l.Version).IsRowVersion();

            // Resolver los seriales históricos duplicados antes de aplicar este índice.
            builder.HasIndex(l => l.Serial).IsUnique().HasFilter("[Serial] IS NOT NULL");
            builder.HasIndex(l => l.SerialFabricante);
            builder.Property(l => l.CantidadInicial).HasColumnType("int");
            builder.Property(l => l.CantidadDisponible).HasColumnType("int");
            builder.Property(l => l.CostoUnitario).HasColumnType("decimal(18,2)");
            builder.Property(l => l.FechaIngreso).HasDefaultValueSql("GETDATE()");
            builder.Property(l => l.GarantiaProveedorDias).HasDefaultValue(0);
            builder.Property(l => l.Observaciones).HasMaxLength(255);

            builder.Property(l => l.FechaFinGarantiaProveedor)
                .HasComputedColumnSql(
                    "CASE WHEN [IdCompraDetalle] IS NOT NULL AND [GarantiaProveedorDias] > 0 " +
                    "THEN DATEADD(DAY, [GarantiaProveedorDias], [FechaIngreso]) END", stored: false)
                .ValueGeneratedOnAddOrUpdate();

            builder.HasOne(l => l.CompraDetalle)
                .WithMany(c => c.Lotes)
                .HasForeignKey(l => l.IdCompraDetalle)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(l => l.Producto)
                .WithMany(p => p.Lotes)
                .HasForeignKey(l => l.IdProducto)
                .OnDelete(DeleteBehavior.NoAction);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LoteProducto_CantidadInicial", "[CantidadInicial] > 0");
                t.HasCheckConstraint("CK_LoteProducto_CantidadDisponible", "[CantidadDisponible] >= 0");
                t.HasCheckConstraint("CK_LoteProducto_CostoUnitario", "[CostoUnitario] >= 0");
                t.HasCheckConstraint("CK_LoteProducto_GarantiaProveedorDias", "[GarantiaProveedorDias] >= 0");
                t.HasCheckConstraint("CK_LoteProducto_GarantiaSinCompra",
                    "[IdCompraDetalle] IS NOT NULL OR [GarantiaProveedorDias] = 0");
                t.HasCheckConstraint("CK_LoteProducto_Estado",
                    "[Estado] IN ('DISPONIBLE','RESERVADO','VENDIDO','CONSUMIDO','DEFECTUOSO'," +
                    "'EN_GARANTIA_PROVEEDOR','EN_REVISION','BAJA')");
                t.HasCheckConstraint("CK_LoteProducto_Propiedad", "[Propiedad] IN ('DEL_LOCAL','DEL_CLIENTE')");
                t.HasCheckConstraint("CK_LoteProducto_Custodia",
                    "[Custodia] IN ('LOCAL','CLIENTE','EN_TRANSITO','PROVEEDOR','FUERA_DE_CUSTODIA')");
                t.HasCheckConstraint("CK_LoteProducto_UnidadIndividualizada",
                    "[EsIndividualizado] = 0 OR ([Serial] IS NOT NULL AND LEN(LTRIM(RTRIM([Serial]))) > 0 " +
                    "AND [CantidadInicial] = 1 AND [CantidadDisponible] BETWEEN 0 AND 1 " +
                    "AND [Estado] IS NOT NULL AND [Propiedad] IS NOT NULL AND [Custodia] IS NOT NULL)");
                t.HasCheckConstraint("CK_LoteProducto_DisponibilidadIndividualizada",
                    "[EsIndividualizado] = 0 OR ([Estado] = 'DISPONIBLE' AND [CantidadDisponible] = 1 " +
                    "AND [Propiedad] = 'DEL_LOCAL' AND [Custodia] = 'LOCAL') " +
                    "OR ([Estado] <> 'DISPONIBLE' AND [CantidadDisponible] = 0)");
            });
        }
    }
}
