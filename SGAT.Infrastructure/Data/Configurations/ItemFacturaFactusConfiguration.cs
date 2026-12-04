using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations;

internal static class ItemFacturaFactusConfiguration
{
    internal static void Configure(OwnedNavigationBuilder<FacturaFactus, ItemFacturaFactus> builder)
    {
        builder.ToTable("FacturasFactusItems");
        builder.Property(i => i.Cantidad).HasPrecision(18, 2);
        builder.Property(i => i.Precio).HasPrecision(18, 2);
        builder.OwnsMany(i => i.Impuestos, ImpuestoFacturaFactusConfiguration.Configure);
    }
}
