using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Paginacion;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Web.ViewModels.Inventario;

public sealed class ExistenciasIndexViewModel
{
    [StringLength(100), Display(Name = "Producto o código")] public string? Termino { get; set; }
    [EnumDataType(typeof(SituacionExistencias))] public SituacionExistencias Situacion { get; set; }
    public int Pagina { get; set; } = 1;

    [BindNever] public PagedResult<ExistenciaProductoDto> Resultado { get; set; } = new();
    [BindNever] public ResumenExistenciasDto Resumen { get; set; } = new(0, 0, 0, 0, 0, 0);
    public int TotalPaginas => TextoInventario.Paginas(Resultado.TotalCount);

    public FiltroExistenciasDto ADto() => new(Termino, Situacion, Pagina);
}

public sealed class ProductoExistenciasViewModel
{
    public int Id { get; set; }
    [StringLength(100)] public string? Serial { get; set; }
    [Display(Name = "Estado de la unidad")] public EstadoLoteProductoEnum? Estado { get; set; }
    [Display(Name = "Movimiento")] public TipoMovimientoEnum? Tipo { get; set; }
    public int PaginaUnidades { get; set; } = 1;
    public int PaginaMovimientos { get; set; } = 1;

    [BindNever] public ProductoExistenciasDto? Datos { get; set; }
    public bool HayFiltros => Estado.HasValue || Tipo.HasValue || !string.IsNullOrWhiteSpace(Serial);

    public FiltroProductoExistenciasDto ADto() => new(Id, Serial, Estado, Tipo, PaginaUnidades, PaginaMovimientos);

    // Cada lista avanza por separado y conserva la página de la otra.
    public Dictionary<string, string> Ruta(int paginaUnidades, int paginaMovimientos)
    {
        var ruta = new Dictionary<string, string>
        {
            ["id"] = Id.ToString(), ["PaginaUnidades"] = paginaUnidades.ToString(), ["PaginaMovimientos"] = paginaMovimientos.ToString()
        };
        if (!string.IsNullOrWhiteSpace(Serial)) ruta["Serial"] = Serial;
        if (Estado is { } estado) ruta["Estado"] = estado.ToString();
        if (Tipo is { } tipo) ruta["Tipo"] = tipo.ToString();
        return ruta;
    }
}

public static class TextoInventario
{
    public static List<string?> PorRenglon(string? texto)
    {
        var renglones = (texto ?? "").Split('\n').Select(s => s.Trim() is { Length: > 0 } serial ? serial : null).ToList();
        while (renglones.Count > 0 && renglones[^1] is null) renglones.RemoveAt(renglones.Count - 1);
        return renglones;
    }

    public static int Paginas(int total) => (int)Math.Ceiling(total / (double)PaginacionHelper.TamanoPredeterminado);

    public static string Nombre(this EstadoLoteProductoEnum estado) => estado switch
    {
        EstadoLoteProductoEnum.DISPONIBLE => "Disponible",
        EstadoLoteProductoEnum.RESERVADO => "Reservada",
        EstadoLoteProductoEnum.VENDIDO => "Vendida",
        EstadoLoteProductoEnum.CONSUMIDO => "Usada en una orden",
        EstadoLoteProductoEnum.DEFECTUOSO => "Defectuosa",
        EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR => "En garantía del proveedor",
        EstadoLoteProductoEnum.EN_REVISION => "En revisión",
        EstadoLoteProductoEnum.BAJA => "Dada de baja",
        _ => estado.ToString()
    };

    public static string Nombre(this CustodiaLoteProductoEnum custodia) => custodia switch
    {
        CustodiaLoteProductoEnum.LOCAL => "En el local",
        CustodiaLoteProductoEnum.CLIENTE => "Con el cliente",
        CustodiaLoteProductoEnum.EN_TRANSITO => "En tránsito",
        CustodiaLoteProductoEnum.PROVEEDOR => "Con el proveedor",
        CustodiaLoteProductoEnum.FUERA_DE_CUSTODIA => "Fuera del local",
        _ => custodia.ToString()
    };

    public static string Nombre(this TipoMovimientoEnum tipo) => tipo switch
    {
        TipoMovimientoEnum.COMPRA => "Compra",
        TipoMovimientoEnum.VENTA => "Venta entregada",
        TipoMovimientoEnum.RESERVA => "Reserva",
        TipoMovimientoEnum.LIBERACION_RESERVA => "Reserva liberada",
        TipoMovimientoEnum.INGRESO_PROPIO => "Ingreso sin compra",
        TipoMovimientoEnum.CONSUMO_SERVICIO => "Entregada en una orden",
        TipoMovimientoEnum.BLOQUEO_DEFECTO => "Bloqueo por defecto",
        TipoMovimientoEnum.SALIDA_GARANTIA_PROVEEDOR => "Envío al proveedor",
        TipoMovimientoEnum.ENTRADA_GARANTIA_PROVEEDOR => "Regreso del proveedor",
        TipoMovimientoEnum.RECUPERACION_PRODUCTO => "Recuperación",
        TipoMovimientoEnum.SALIDA_REEMPLAZO_CLIENTE => "Reemplazo entregado",
        TipoMovimientoEnum.BAJA_PRODUCTO => "Baja",
        TipoMovimientoEnum.DEVOLUCION_VENTA => "Devolución de una venta",
        TipoMovimientoEnum.AJUSTE_ENTRADA => "Ajuste de entrada",
        TipoMovimientoEnum.AJUSTE_SALIDA => "Ajuste de salida",
        _ => tipo.ToString()
    };
}
