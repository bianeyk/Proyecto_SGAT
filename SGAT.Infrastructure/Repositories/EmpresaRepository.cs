using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class EmpresaRepository(ApplicationDbContext context)
    : GenericRepository<Empresa>(context), IEmpresaRepository
{
    public Task<Empresa?> GetByNitAsync(string nit) =>
        _dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.Nit == nit);

    public Task<bool> NitExisteAsync(string nit, int? excluirId = null) =>
        _dbSet.AnyAsync(e => e.Nit == nit && (!excluirId.HasValue || e.IdEmpresa != excluirId.Value));
}
