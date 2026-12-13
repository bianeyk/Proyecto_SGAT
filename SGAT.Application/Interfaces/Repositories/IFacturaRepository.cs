using SGAT.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.Interfaces.Repositories
{
    public interface IFacturaRepository:IGenericRepository<Factura>
    {
        Task<Factura?> GetByNumeroAsync(string numeroFactura);
        Task<Factura?> GetConDetallesAsync(int id);
        Task<IEnumerable<Factura>> GetByClienteAsync(int idCliente);
        Task<IEnumerable<Factura>> GetPendientesAsync();
        Task<string> GenerarNumeroFacturaAsync();
        Task<bool> TieneUltimoNumeroAsync(string numeroFactura);
        Task<IReadOnlyList<Factura>> GetTodasConDetallesAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<Cliente>> GetClientesActivosAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<Producto>> GetProductosActivosAsync(CancellationToken cancellationToken);
        // Productos controlados por unidades, que la factura todavía no sabe descontar.
        Task<bool> TienenUnidadesAsync(IReadOnlyCollection<int> productos, CancellationToken cancellationToken);
        Task<Cliente?> GetClienteActivoAsync(int idCliente, CancellationToken cancellationToken);
        // La base no borra en cascada: las líneas se retiran antes de reemplazarlas o de eliminar la factura.
        void RetirarDetalles(Factura factura);
        Task PersistirAsync(Factura factura, CancellationToken cancellationToken);
    }
}
