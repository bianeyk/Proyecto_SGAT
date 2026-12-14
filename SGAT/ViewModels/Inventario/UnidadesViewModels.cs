using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Inventario;
using SGAT.Web.ModelBinding;

namespace SGAT.Web.ViewModels.Inventario;

public sealed class CambiarUnidadViewModel
{
    [EnumDataType(typeof(AccionUnidad), ErrorMessage = "Selecciona una acción válida.")] public AccionUnidad? Accion { get; set; }
    [Required(ErrorMessage = "Escribe el motivo."), StringLength(180, ErrorMessage = "El motivo admite máximo 180 caracteres.")]
    public string Motivo { get; set; } = "";
    [Required(ErrorMessage = "Recarga la página e inténtalo de nuevo.")] public string Version { get; set; } = "";
    public Guid Operacion { get; set; }
}

public sealed class IngresoPropioViewModel
{
    public Guid Operacion { get; set; } = Guid.NewGuid();
    public int IdProducto { get; set; }

    [Required(ErrorMessage = "Selecciona de dónde viene."), EnumDataType(typeof(OrigenIngreso), ErrorMessage = "Selecciona de dónde viene.")]
    [Display(Name = "De dónde viene")] public OrigenIngreso? Origen { get; set; }

    [Range(1, 50, ErrorMessage = "Entre 1 y 50 unidades.")] public int Cantidad { get; set; } = 1;

    [Required(ErrorMessage = "Escribe el costo."), Importe, Range(0, 99999999.99, ErrorMessage = "Ingresa un costo válido.")]
    [Display(Name = "Costo por unidad")] public decimal? CostoUnitario { get; set; }

    [Display(Name = "Confirmo que el costo es cero")] public bool ConfirmaCostoCero { get; set; }

    [Required(ErrorMessage = "Escribe el motivo."), StringLength(180, ErrorMessage = "El motivo admite máximo 180 caracteres.")]
    public string Motivo { get; set; } = "";

    // Uno por renglón, en el orden de las unidades. Un renglón vacío es una unidad sin serial de fábrica.
    [PreserveString, StringLength(8000, ErrorMessage = "La lista de seriales es demasiado larga.")]
    [Display(Name = "Seriales de fábrica")] public string? Seriales { get; set; }

    [BindNever] public string Producto { get; set; } = "";

    public IngresoPropioDto ADto() => new(Operacion, IdProducto, Origen!.Value, Cantidad, CostoUnitario!.Value, ConfirmaCostoCero,
        TextoInventario.PorRenglon(Seriales), Motivo);
}

public static class TextoUnidad
{
    public static string Nombre(this OrigenIngreso origen) => origen switch
    {
        OrigenIngreso.Recuperacion => "Recuperación: pieza propia que se rescató",
        OrigenIngreso.Retoma => "Retoma: se recibió de un cliente como parte de pago",
        OrigenIngreso.Desarme => "Desarme: se sacó de un equipo del negocio",
        OrigenIngreso.Reposicion => "Reposición: la entregó el proveedor por una garantía",
        _ => origen.ToString()
    };

    public static (string Titulo, string Explicacion) Texto(this AccionUnidad accion) => accion switch
    {
        AccionUnidad.ReportarDefecto => ("Reportar un defecto", "Sale de existencias de inmediato y queda apartada en el local."),
        AccionUnidad.IniciarRevision => ("Iniciar la revisión", "Sigue apartada mientras se comprueba si sirve."),
        AccionUnidad.Recuperar => ("Recuperar", "Se comprobó que sirve. Vuelve a estar disponible."),
        AccionUnidad.DarDeBaja => ("Dar de baja", "No sirve. Sale del local y deja de contar en el valor del inventario."),
        AccionUnidad.SolicitarBaja => ("Solicitar la baja", "La unidad sigue donde está hasta que el Administrador confirme la baja."),
        AccionUnidad.AjustarSalida => ("Ajustar: la unidad no está", "Úsalo si falta en el conteo, se perdió o se registró de más."),
        AccionUnidad.Reincorporar => ("Ajustar: la unidad apareció", "Corrige una baja o un ajuste. Vuelve en revisión, y al recuperarla queda disponible."),
        _ => (accion.ToString(), "")
    };
}
