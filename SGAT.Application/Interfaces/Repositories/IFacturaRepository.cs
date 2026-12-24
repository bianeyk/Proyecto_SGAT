using SGAT.Application.DTOs.Garantias;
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
        // Las no anuladas, con sus líneas y garantías, para modificarlas.
        Task<IReadOnlyList<Factura>> VigentesDeOrdenAsync(int idOrden, CancellationToken cancellationToken);
        Task<int> GarantiaDiasGuardadaAsync(int id, CancellationToken cancellationToken);
        // El plazo con que se entregó la orden, si la factura que lo fijó se anuló.
        Task<int?> DiasGarantiaAnuladaAsync(int idOrden, CancellationToken cancellationToken);
        Task<IReadOnlyList<PlazoProductoDto>> PlazosAsync(IReadOnlyCollection<int> productos, CancellationToken cancellationToken);
        Task<bool> TieneReclamacionesAsync(int id, CancellationToken cancellationToken);
        Task<IEnumerable<Factura>> GetByClienteAsync(int idCliente);
        Task<IEnumerable<Factura>> GetPendientesAsync();
        Task<string> GenerarNumeroFacturaAsync();
        Task<bool> TieneUltimoNumeroAsync(string numeroFactura);
        Task<IReadOnlyList<Factura>> GetTodasConDetallesAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<Cliente>> GetClientesActivosAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<Producto>> GetProductosActivosAsync(CancellationToken cancellationToken);
        Task<Cliente?> GetClienteActivoAsync(int idCliente, CancellationToken cancellationToken);
        // La base no borra en cascada: las líneas se retiran antes de reemplazarlas o de eliminar la factura.
        void RetirarDetalles(Factura factura);
        Task<Producto?> GetProductoActivoAsync(int idProducto, CancellationToken cancellationToken);
        Task<LoteProducto?> GetLoteAsync(int idLoteProducto, CancellationToken cancellationToken);
        Task PersistirAsync(Factura factura, CancellationToken cancellationToken);
    }
}
