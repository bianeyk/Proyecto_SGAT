using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs;

// Un importe no admite negativos ni más de dos decimales. Se rechaza en vez de redondear.
[AttributeUsage(AttributeTargets.Property)]
public sealed class ImporteAttribute : ValidationAttribute
{
    public const string Mensaje = "El valor debe ser mayor o igual a 0 y tener máximo dos decimales.";

    public ImporteAttribute() : base(Mensaje) { }

    public static bool EsImporte(decimal valor) => valor >= 0 && decimal.Round(valor, 2) == valor;

    public override bool IsValid(object? value) => value is null || value is decimal valor && EsImporte(valor);
}
