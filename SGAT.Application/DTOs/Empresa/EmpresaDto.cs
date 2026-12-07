namespace SGAT.Application.DTOs.Empresa;

public sealed record EmpresaDto(
    int IdEmpresa,
    string Nombre,
    string Nit,
    string? Direccion,
    string? Telefono,
    string? Email,
    string? Politicas,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
