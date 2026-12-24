using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.Cliente;
using SGAT.Application.DTOs.Equipo;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.DTOs.Producto;
using SGAT.Application.DTOs.Rol;
using SGAT.Application.DTOs.Usuario;
using SGAT.Web.ViewModels.Account;
using SGAT.Web.ViewModels.Factura;

namespace SGAT.Tests.Validaciones;

public sealed class DtoValidacionTests
{
    private static IList<ValidationResult> Validar(object modelo)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void CrearClienteDto_Valido_NoTieneErrores()
    {
        var dto = new CrearClienteDto
        {
            NumDocumento = "1234567890",
            Nombre = "Ana Pérez",
            Telefono = "3001234567",
            Email = "ana@ejemplo.com",
            Direccion = "Calle 10 # 20-30"
        };

        Assert.Empty(Validar(dto));
    }

    [Fact]
    public void CrearClienteDto_EmailYDocumentoInvalidos_ReportaErroresEnCamposCorrectos()
    {
        var dto = new CrearClienteDto
        {
            NumDocumento = "ABC-123",
            Nombre = "Ana",
            Telefono = "tel",
            Email = "no-es-correo"
        };

        var errores = Validar(dto);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearClienteDto.NumDocumento)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearClienteDto.Telefono)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearClienteDto.Email)));
    }

    [Fact]
    public void GuardarEquipoDto_FksCeroOModeloVacio_Falla()
    {
        var dto = new GuardarEquipoDto
        {
            IdCliente = 0,
            IdMarca = 0,
            IdCategoriaDispositivo = 0,
            Modelo = ""
        };

        var errores = Validar(dto);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(GuardarEquipoDto.IdCliente)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(GuardarEquipoDto.IdMarca)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(GuardarEquipoDto.IdCategoriaDispositivo)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(GuardarEquipoDto.Modelo)));
    }

    [Fact]
    public void CrearProductoDto_PrecioYCondicionInvalidos_Falla()
    {
        var dto = new CrearProductoDto
        {
            IdCategoriaProducto = 1,
            IdMarca = 1,
            Nombre = "Teclado",
            Condicion = "USADO_INVALIDO",
            PrecioVenta = 0m
        };

        var errores = Validar(dto);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearProductoDto.Condicion)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearProductoDto.PrecioVenta)));
    }

    [Fact]
    public void CrearFacturaDetalleDto_TipoInvalidoOCantidadCero_Falla()
    {
        var dto = new CrearFacturaDetalleDto
        {
            Tipo = "OTRO",
            Descripcion = "Item",
            Cantidad = 0,
            PrecioUnitario = -1m,
            TarifaImpuesto = 150m
        };

        var errores = Validar(dto);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearFacturaDetalleDto.Tipo)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearFacturaDetalleDto.Cantidad)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearFacturaDetalleDto.PrecioUnitario)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearFacturaDetalleDto.TarifaImpuesto)));
    }

    [Fact]
    public void CrearFacturaDto_SinDetallesOGarantiaFueraDeRango_Falla()
    {
        var dto = new CrearFacturaDto
        {
            IdCliente = 1,
            MetodoPago = "EFECTIVO",
            GarantiaDias = 4000,
            Detalles = []
        };

        var errores = Validar(dto);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearFacturaDto.GarantiaDias)));
        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearFacturaDto.Detalles)));
    }

    [Fact]
    public void FacturaFormularioViewModel_ObservacionesSuperan2000Caracteres_Falla()
    {
        var vm = new FacturaFormularioViewModel
        {
            IdCliente = 1,
            MetodoPago = "EFECTIVO",
            Observaciones = new string('a', 2001),
            Detalles =
            [
                new CrearFacturaDetalleDto
                {
                    Tipo = "SERVICIO",
                    Descripcion = "Mantenimiento",
                    Cantidad = 1,
                    PrecioUnitario = 50000m
                }
            ]
        };

        var errores = Validar(vm);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(FacturaFormularioViewModel.Observaciones)));
    }

    [Fact]
    public void UsuarioCreateDtoYUsuarioFiltroDto_ValidanReglas()
    {
        var crear = new UsuarioCreateDto
        {
            NombreCompleto = "Admin",
            Email = "admin@ejemplo.com",
            Password = "Password123!",
            ConfirmPassword = "OtraPassword123!",
            Rol = "Administrador"
        };

        var filtro = new UsuarioFiltroDto
        {
            Termino = "a",
            Pagina = 0,
            TamanoPagina = 500
        };

        Assert.Contains(Validar(crear), e => e.MemberNames.Contains(nameof(UsuarioCreateDto.ConfirmPassword)));

        var erroresFiltro = Validar(filtro);
        Assert.Contains(erroresFiltro, e => e.MemberNames.Contains(nameof(UsuarioFiltroDto.Termino)));
        Assert.Contains(erroresFiltro, e => e.MemberNames.Contains(nameof(UsuarioFiltroDto.Pagina)));
        Assert.Contains(erroresFiltro, e => e.MemberNames.Contains(nameof(UsuarioFiltroDto.TamanoPagina)));
    }

    [Fact]
    public void RolCreateDtoYLoginViewModel_ValidanLongitudesMaximas()
    {
        var rol = new RolCreateDto { Nombre = new string('R', 51) };
        var login = new LoginViewModel
        {
            UserName = "user@ejemplo.com",
            Password = new string('p', 101)
        };

        Assert.Contains(Validar(rol), e => e.MemberNames.Contains(nameof(RolCreateDto.Nombre)));
        Assert.Contains(Validar(login), e => e.MemberNames.Contains(nameof(LoginViewModel.Password)));
    }
}
