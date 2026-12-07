namespace SGAT.Application.DTOs.Equipo;

public sealed record EquipoListadoDto(int IdEquipo, int IdCliente, string Cliente, string Documento,
    string Marca, string Modelo, string? Serial, string EstadoServicio, bool Activo, bool ClienteActivo);

public sealed record OrdenEquipoDto(int Id, string Codigo, DateTime Ingreso, string Estado);

public sealed record EquipoDetalleDto(EquipoDto Equipo, IReadOnlyList<OrdenEquipoDto> Ordenes, int TotalOrdenes);

public record CrearEquipoDto(int IdCliente, int IdMarca, int IdCategoriaDispositivo,
    string Modelo, string? Serial, string? Descripcion)
{
    internal GuardarEquipoDto ParaGuardar(string version = "") => new()
    {
        IdCliente = IdCliente, IdMarca = IdMarca, IdCategoriaDispositivo = IdCategoriaDispositivo,
        Modelo = Modelo, Serial = Serial, Descripcion = Descripcion, Version = version
    };
}

public sealed record EditarEquipoDto(CrearEquipoDto Datos, string Version);
