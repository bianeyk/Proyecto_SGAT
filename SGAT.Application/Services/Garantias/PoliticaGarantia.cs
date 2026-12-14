using Microsoft.Extensions.Options;
using SGAT.Application.Interfaces.Services;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

public sealed record PlazoGarantia
{
    public int Sugerido { get; init; }
    public int Minimo { get; init; }
}

// Se llena desde la sección "Garantias" de garantias.json. Estos valores son los de partida.
public sealed class PlazosGarantiaOptions
{
    public const string Seccion = "Garantias";
    public const int Maximo = 3650;

    public PlazoGarantia Nuevo { get; set; } = new() { Sugerido = 365, Minimo = 365 };
    public PlazoGarantia Usado { get; set; } = new() { Sugerido = 90, Minimo = 90 };
    public PlazoGarantia Remanufacturado { get; set; } = new() { Sugerido = 90, Minimo = 90 };
    public PlazoGarantia Servicio { get; set; } = new() { Sugerido = 90, Minimo = 90 };

    public bool EsValida() => new[] { Nuevo, Usado, Remanufacturado, Servicio }
        .All(p => p.Minimo >= 1 && p.Sugerido >= p.Minimo && p.Sugerido <= Maximo);
}

// Los mínimos están pendientes de validación jurídica (RF-GCL-23).
public sealed class PoliticaGarantia(IOptions<PlazosGarantiaOptions> opciones) : IPoliticaGarantia
{
    public static readonly IPoliticaGarantia Predeterminada = new PoliticaGarantia(Options.Create(new PlazosGarantiaOptions()));

    public int Sugerido(CondicionProductoEnum? condicion) => Plazo(condicion).Sugerido;

    public int Minimo(CondicionProductoEnum? condicion) => Plazo(condicion).Minimo;

    public int Predeterminado(CondicionProductoEnum? condicion, int? diasCatalogo) =>
        Math.Max(diasCatalogo ?? Sugerido(condicion), Minimo(condicion));

    public void Exigir(int dias, CondicionProductoEnum? condicion)
    {
        if (dias < Minimo(condicion) || dias > PlazosGarantiaOptions.Maximo)
            throw new ArgumentException($"La garantía de {Texto(condicion)} debe estar entre {Minimo(condicion)} y {PlazosGarantiaOptions.Maximo} días.");
    }

    private PlazoGarantia Plazo(CondicionProductoEnum? condicion) => condicion switch
    {
        null => opciones.Value.Servicio,
        CondicionProductoEnum.NUEVO => opciones.Value.Nuevo,
        CondicionProductoEnum.USADO => opciones.Value.Usado,
        CondicionProductoEnum.REMANUFACTURADO => opciones.Value.Remanufacturado,
        _ => throw new ArgumentException("La condición del producto no es válida.")
    };

    private static string Texto(CondicionProductoEnum? condicion) => condicion switch
    {
        null => "un servicio",
        CondicionProductoEnum.NUEVO => "un producto nuevo",
        CondicionProductoEnum.USADO => "un producto usado",
        _ => "un producto remanufacturado"
    };
}
