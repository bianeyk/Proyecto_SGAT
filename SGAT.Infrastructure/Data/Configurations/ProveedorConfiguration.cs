using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations
{
    public class ProveedorConfiguration
        : IEntityTypeConfiguration<Proveedor>
    {
        public void Configure(
            EntityTypeBuilder<Proveedor> builder)
        {

            builder.HasKey(p => p.IdProveedor);
            builder.Property(p => p.Nombre).HasMaxLength(LimitesValidacion.NombreProveedorMaximo).IsRequired();
            builder.Property(p => p.Nit).HasMaxLength(LimitesValidacion.NitProveedorMaximo).IsRequired();
            builder.Property(p => p.Contacto).HasMaxLength( LimitesValidacion.ContactoProveedorMaximo).IsRequired(false);
            builder.Property(p => p.Telefono).HasMaxLength(LimitesValidacion.TelefonoProveedorMaximo).IsRequired();
            builder.Property(p => p.Email).HasMaxLength( LimitesValidacion.EmailProveedorMaximo).IsRequired(false);
            builder.Property(p => p.Direccion).HasMaxLength(LimitesValidacion.DireccionProveedorMaximo).IsRequired(false);
            builder.Property(p => p.Activo).HasDefaultValue(true).IsRequired();
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("GETDATE()").IsRequired();
            builder.HasIndex(p => p.Nit).IsUnique();
            builder.HasIndex(p => p.Nombre);
            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Proveedor_Nombre_NoVacio","LEN(LTRIM(RTRIM([Nombre]))) > 0");

                t.HasCheckConstraint("CK_Proveedor_Nit_NoVacio","LEN(LTRIM(RTRIM([Nit]))) > 0");

                t.HasCheckConstraint("CK_Proveedor_Telefono_NoVacio","LEN(LTRIM(RTRIM([Telefono]))) > 0");
            });
        }
    }
}