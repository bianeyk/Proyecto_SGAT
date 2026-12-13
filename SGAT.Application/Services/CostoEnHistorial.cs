using SGAT.Application.DTOs;

namespace SGAT.Application.Services;

// El resultado técnico anota el costo al final del comentario. Quien no responde por la orden no debe verlo.
internal static class CostoEnHistorial
{
    private const string Marca = " Costo total:";

    public static string Agregar(string nota, decimal costo) => $"{nota}{Marca} {costo.Cifra()}.";

    public static string? Quitar(string? comentario)
    {
        var inicio = comentario?.IndexOf(Marca, StringComparison.OrdinalIgnoreCase) ?? -1;
        return inicio < 0 ? comentario : comentario![..inicio];
    }
}
