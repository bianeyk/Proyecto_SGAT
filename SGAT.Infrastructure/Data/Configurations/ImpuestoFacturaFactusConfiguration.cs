using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations;

internal static class ImpuestoFacturaFactusConfiguration
{
    internal static void Configure(OwnedNavigationBuilder<ItemFacturaFactus, ImpuestoFacturaFactus> builder)
    {
        builder.ToTable("FacturasFactusItemsImpuestos");
        builder.Property(i => i.Tarifa).HasPrecision(5, 2);
    }
}
