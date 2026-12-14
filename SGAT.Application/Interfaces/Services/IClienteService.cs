using SGAT.Application.DTOs.Cliente;
using SGAT.Application.DTOs.Paginacion;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.Interfaces.Services
{
    public interface IClienteService
    {
        Task<ClienteDto?> GetByIdAsync(int id);
        Task<ClienteDto?> GetByNumDocAsync(string numDoc);
        Task<PagedResult<ClienteDto>> GetPageAsync(string? termino, int pagina, int tamanoPagina);
        Task<PagedResult<ClienteDto>> GetPageAsync(FiltroClientesDto filtro, CancellationToken cancellationToken);
        Task<ClienteDto> CrearAsync(CrearClienteDto dto, string idUsuarioCrea);
        Task<ClienteDto> ActualizarAsync(int id, ActualizarClienteDto dto);
    }
}
