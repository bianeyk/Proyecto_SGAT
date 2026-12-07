using SGAT.Application.DTOs.Empresa;

namespace SGAT.Application.Interfaces.Services;

public interface IEmpresaService
{
    Task<IEnumerable<EmpresaDto>> GetTodasAsync();
    Task<EmpresaDto?> GetByIdAsync(int id);
    Task<EmpresaDto> CrearAsync(GuardarEmpresaDto dto);
    Task<EmpresaDto> ActualizarAsync(int id, GuardarEmpresaDto dto);
    Task EliminarAsync(int id);
}
