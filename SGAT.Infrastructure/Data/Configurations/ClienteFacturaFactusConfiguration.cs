using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations;

internal static class ClienteFacturaFactusConfiguration
{
    internal static void Configure(OwnedNavigationBuilder<FacturaFactus, ClienteFacturaFactus> builder)
    {
        builder.Property(c => c.CodigoTipoDocumento).IsRequired();
        builder.Property(c => c.Identificacion).IsRequired();
        builder.Property(c => c.CodigoOrganizacionLegal).IsRequired();
    }
}
