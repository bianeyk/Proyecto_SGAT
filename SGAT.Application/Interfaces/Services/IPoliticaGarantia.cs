using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Interfaces.Services;

// Plazos que el negocio sugiere y el mínimo que autoriza. La condición null es la del servicio.
public interface IPoliticaGarantia
{
    int Sugerido(CondicionProductoEnum? condicion);
    int Minimo(CondicionProductoEnum? condicion);
    // El del catálogo si lo tiene, nunca por debajo del mínimo.
    int Predeterminado(CondicionProductoEnum? condicion, int? diasCatalogo);
    // Lanza ArgumentException si el plazo no está autorizado.
    void Exigir(int dias, CondicionProductoEnum? condicion);
}
