using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.Data;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Infrastructure.Services
{
    public sealed class FechaServidorService : IFechaServidorService
    {
        private readonly ApplicationDbContext _context;

        public FechaServidorService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DateTime> ObtenerFechaHoraActualAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Database
                .SqlQueryRaw<DateTime>("SELECT GETDATE() AS [Value]")
                .SingleAsync(cancellationToken);
        }
    }
}
