namespace SGAT.Application.Services;

// Lee la explicación que guarda cada registro de Auditorias.
public static class DetalleRegistro
{
    public static string? De(string? valoresNuevos) => RegistroTaller.Detalle(valoresNuevos);
}
