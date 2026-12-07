using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Data.Configurations;

public class FacturaFactusConfiguration : IEntityTypeConfiguration<FacturaFactus>
{
    public void Configure(EntityTypeBuilder<FacturaFactus> builder)
    {
        builder.HasKey(f => f.CodigoReferencia);
        builder.OwnsOne(f => f.Cliente, ClienteFacturaFactusConfiguration.Configure);
        builder.Navigation(f => f.Cliente).IsRequired();
        builder.OwnsMany(f => f.Pagos, PagoFacturaFactusConfiguration.Configure);
        builder.OwnsMany(f => f.Items, ItemFacturaFactusConfiguration.Configure);
    }
}
