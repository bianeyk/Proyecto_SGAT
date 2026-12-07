using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface IEmpresaRepository : IGenericRepository<Empresa>
{
    Task<Empresa?> GetByNitAsync(string nit);
    Task<bool> NitExisteAsync(string nit, int? excluirId = null);
}
