using System;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Application.Interfaces.Services
{
    public interface IFechaServidorService
    {
        Task<DateTime> ObtenerFechaHoraActualAsync(CancellationToken cancellationToken = default);
    }
}
