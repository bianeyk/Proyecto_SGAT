using Microsoft.EntityFrameworkCore;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data.Configurations;

namespace SGAT.Tests.Factus;

public sealed class FactusModeloTests
{
    private sealed class Contexto(DbContextOptions<Contexto> opciones) : DbContext(opciones)
    {
        protected override void OnModelCreating(ModelBuilder builder) =>
            builder.ApplyConfiguration(new FacturaFactusConfiguration());
    }

    [Fact]
    public void ModeloConservaPropiedadYPrecisionDeImportes()
    {
        using var contexto = new Contexto(new DbContextOptionsBuilder<Contexto>()
            .UseSqlServer("Server=localhost;Database=NoSeConecta;Integrated Security=true;TrustServerCertificate=true").Options);
        var factura = contexto.Model.FindEntityType(typeof(FacturaFactus))!;
        Assert.Equal(nameof(FacturaFactus.CodigoReferencia), Assert.Single(factura.FindPrimaryKey()!.Properties).Name);
        Assert.True(factura.FindNavigation(nameof(FacturaFactus.Cliente))!.ForeignKey.IsRequiredDependent);
        foreach (var tipo in new[] { typeof(ClienteFacturaFactus), typeof(PagoFacturaFactus), typeof(ItemFacturaFactus), typeof(ImpuestoFacturaFactus) })
            Assert.True(contexto.Model.GetEntityTypes().Single(e => e.ClrType == tipo).IsOwned());
        var item = contexto.Model.GetEntityTypes().Single(e => e.ClrType == typeof(ItemFacturaFactus));
        Assert.Equal(18, item.FindProperty(nameof(ItemFacturaFactus.Precio))!.GetPrecision());
        Assert.Equal(2, item.FindProperty(nameof(ItemFacturaFactus.Precio))!.GetScale());
    }
}
