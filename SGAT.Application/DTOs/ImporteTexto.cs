using System.Globalization;

namespace SGAT.Application.DTOs;

// Importes como se escriben en Colombia: 25.000,50. Solo para mostrar.
// La cultura general usa punto decimal porque así llegan los números de los formularios.
public static class ImporteTexto
{
    private static readonly NumberFormatInfo Colombia = new()
    {
        NumberDecimalSeparator = ",", NumberGroupSeparator = ".", NumberGroupSizes = [3], NumberDecimalDigits = 2
    };

    public static string Cifra(this decimal valor) => valor.ToString("N2", Colombia);

    public static string Pesos(this decimal valor) => $"$ {valor.Cifra()}";
}
