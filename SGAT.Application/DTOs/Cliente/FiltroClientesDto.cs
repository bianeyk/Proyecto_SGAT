namespace SGAT.Application.DTOs.Cliente;

public sealed record FiltroClientesDto
{
    public string? Termino { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 25;
    public bool? EsColaborador { get; init; }
    public bool? Activo { get; init; }
}
