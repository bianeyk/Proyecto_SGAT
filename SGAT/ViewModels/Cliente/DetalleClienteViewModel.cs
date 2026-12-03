using SGAT.Application.DTOs.Cliente;
using SGAT.Application.DTOs.Equipo;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Web.ViewModels.Cliente;

public sealed record DetalleClienteViewModel(ClienteDto Cliente, PagedResult<EquipoDto> Equipos, int Pagina);
