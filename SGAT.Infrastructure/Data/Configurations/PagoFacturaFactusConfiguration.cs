using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations;

internal static class PagoFacturaFactusConfiguration
{
    internal static void Configure(OwnedNavigationBuilder<FacturaFactus, PagoFacturaFactus> builder)
    {
        builder.ToTable("FacturasFactusPagos");
        builder.Property(p => p.Monto).HasPrecision(18, 2);
    }
}
