using SGAT.Application.DTOs.Empresa;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;

namespace SGAT.Application.Services;

public sealed class EmpresaService(IEmpresaRepository empresas) : IEmpresaService
{
    public async Task<IEnumerable<EmpresaDto>> GetTodasAsync() =>
        (await empresas.GetAllAsync()).OrderBy(e => e.Nombre).Select(Mapear);

    public async Task<EmpresaDto?> GetByIdAsync(int id)
    {
        ValidarId(id);
        var empresa = await empresas.GetByIdAsync(id);
        return empresa is null ? null : Mapear(empresa);
    }

    public async Task<EmpresaDto> CrearAsync(GuardarEmpresaDto dto)
    {
        Validar(dto);
        var nit = Normalizar(dto.Nit);
        if (await empresas.NitExisteAsync(nit))
            throw new InvalidOperationException("Ya existe una empresa con este NIT.");

        var empresa = Construir(dto, nit);
        await empresas.AddAsync(empresa);
        if (!await empresas.SaveChangesAsync())
            throw new InvalidOperationException("No fue posible registrar la empresa.");
        return Mapear(empresa);
    }

    public async Task<EmpresaDto> ActualizarAsync(int id, GuardarEmpresaDto dto)
    {
        ValidarId(id);
        Validar(dto);
        var empresa = await empresas.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("La empresa no existe.");
        var nit = Normalizar(dto.Nit);
        if (await empresas.NitExisteAsync(nit, id))
            throw new InvalidOperationException("Ya existe otra empresa con este NIT.");

        empresa.Nombre = dto.Nombre.Trim();
        empresa.Nit = nit;
        empresa.Direccion = Limpiar(dto.Direccion);
        empresa.Telefono = Limpiar(dto.Telefono);
        empresa.Email = Limpiar(dto.Email);
        empresa.Politicas = dto.Politicas;
        empresa.UpdatedAt = DateTime.Now;
        await empresas.SaveChangesAsync();
        return Mapear(empresa);
    }

    public async Task EliminarAsync(int id)
    {
        ValidarId(id);
        var empresa = await empresas.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("La empresa no existe.");
        empresas.Delete(empresa);
        if (!await empresas.SaveChangesAsync())
            throw new InvalidOperationException("No fue posible eliminar la empresa.");
    }

    private static Empresa Construir(GuardarEmpresaDto dto, string nit) => new()
    {
        Nombre = dto.Nombre.Trim(), Nit = nit, Direccion = Limpiar(dto.Direccion),
        Telefono = Limpiar(dto.Telefono), Email = Limpiar(dto.Email), Politicas = dto.Politicas
    };

    private static EmpresaDto Mapear(Empresa e) =>
        new(e.IdEmpresa, e.Nombre, e.Nit, e.Direccion, e.Telefono, e.Email,
            e.Politicas, e.CreatedAt, e.UpdatedAt);

    private static void Validar(GuardarEmpresaDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (string.IsNullOrWhiteSpace(dto.Nombre) || string.IsNullOrWhiteSpace(dto.Nit))
            throw new ArgumentException("El nombre y el NIT son obligatorios.");
    }

    private static string Normalizar(string nit)
    {
        var valor = nit.Trim().ToUpperInvariant();
        if (valor.Length > 50 || valor.Any(char.IsControl))
            throw new ArgumentException("El NIT no es válido.");
        return valor;
    }

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static void ValidarId(int id)
    {
        if (id <= 0) throw new ArgumentException("El identificador no es válido.");
    }
}
