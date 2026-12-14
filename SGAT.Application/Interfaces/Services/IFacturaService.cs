using SGAT.Application.DTOs.Factura;
using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.Interfaces.Services
{
    public interface IFacturaService
    {
        Task<IEnumerable<FacturaDto>> GetTodasAsync();
        Task<FacturaDto?> GetByIdAsync(int id);
        Task<IEnumerable<FacturaDto>> GetPendientesAsync();
        Task<FacturaDto> CrearAsync(CrearFacturaDto dto, string idUsuarioCrea);
        Task<bool> AnularAsync(int id, string idUsuario);
        Task<IReadOnlyList<Cliente>> ClientesActivosAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<Producto>> ProductosActivosAsync(CancellationToken cancellationToken);
        Task<FacturaDto> ActualizarAsync(int id, CrearFacturaDto dto, string idUsuario);
        Task<IReadOnlyList<OrdenFacturableDto>> OrdenesFacturablesAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<UnidadDisponibleDto>> UnidadesDisponiblesAsync(int idProducto, CancellationToken cancellationToken);
        Task EntregarProductosAsync(int id, string idUsuario);
        Task DefinirGarantiaAsync(int id, int dias, string idUsuario);
        Task VincularOrdenAsync(int id, int idOrden, string idUsuario);
        Task<bool> EliminarAsync(int id, string idUsuario);
        Task<FacturaDto> ReintentarFacturaElectronicaAsync(int id, CancellationToken cancellationToken);
    }
}

