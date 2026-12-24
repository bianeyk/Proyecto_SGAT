using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Services.Garantias;
using SGAT.Domain.Entities;

namespace SGAT.Web.ViewModels.Factura;

public sealed class FacturaFormularioViewModel
{
    public static IReadOnlyList<(string Codigo, string Nombre)> TiposDocumentoFactus { get; } =
    [
        ("11", "Registro civil"),
        ("12", "Tarjeta de identidad"),
        ("13", "Cédula de ciudadanía"),
        ("21", "Tarjeta de extranjería"),
        ("22", "Cédula de extranjería"),
        ("31", "NIT"),
        ("41", "Pasaporte"),
        ("42", "Documento de identificación extranjero"),
        ("47", "PEP"),
        ("48", "PPT (Permiso por Protección Temporal)"),
        ("50", "NIT de otro país"),
        ("91", "NUIP")
    ];

    public int IdFactura { get; set; }
    public Guid Operacion { get; set; } = Guid.NewGuid();
    [Display(Name = "El cliente se lleva los productos ahora")] public bool EntregarAhora { get; set; } = true;
    [Range(1, int.MaxValue)] public int IdCliente { get; set; }
    [Display(Name = "Orden de servicio")] public int? IdOrdenServicio { get; set; }
    public string? CodigoOrden { get; set; }
    public IReadOnlyList<OrdenFacturableDto> Ordenes { get; set; } = [];
    [DataType(DataType.Date)] public DateTime FechaFactura { get; set; } = DateTime.Today;
    [Required, StringLength(20)] public string MetodoPago { get; set; } = "EFECTIVO";
    [StringLength(2000)] public string? Observaciones { get; set; }
    // Solo para servicios sin orden. Los productos llevan la suya en su línea y las órdenes la definen ellas.
    [Range(1, PlazosGarantiaOptions.Maximo, ErrorMessage = "La garantía debe estar entre {1} y {2} días.")]
    public int? GarantiaDias { get; set; }
    [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true), Display(Name = "Recibido ahora")] public decimal AbonoInicial { get; set; }
    [StringLength(100), Display(Name = "Referencia del pago")] public string? ReferenciaPago { get; set; }
    [StringLength(255), Display(Name = "Observación del pago")] public string? ObservacionPago { get; set; }
    public bool FacturaElectronica { get; set; }
    [Required] public string CodigoDocumentoCliente { get; set; } = "13";
    [Required] public string CodigoOrganizacionLegal { get; set; } = "2";
    public string CodigoTributoCliente { get; set; } = "ZZ";
    public string CodigoMunicipioCliente { get; set; } = "";
    public string ResponsabilidadesCliente { get; set; } = "R-99-PN";
    public string? RazonSocialCliente { get; set; }
    public string? NombresCliente { get; set; }
    public string? ApellidosCliente { get; set; }
    public string FormaPagoFactus { get; set; } = "1";
    public string MetodoPagoFactus { get; set; } = "10";
    [Display(Name = "Vencimiento del saldo")] public string? FechaVencimiento { get; set; }
    [MinLength(1, ErrorMessage = "La factura debe tener al menos un detalle.")]
    public List<CrearFacturaDetalleDto> Detalles { get; set; } = [new()];
    public IReadOnlyList<global::SGAT.Domain.Entities.Cliente> Clientes { get; set; } = [];
    public IReadOnlyList<global::SGAT.Domain.Entities.Producto> Productos { get; set; } = [];

    public CrearFacturaDto ADto() => new()
    {
        Operacion = Operacion, IdCliente = IdCliente, IdOrdenServicio = IdOrdenServicio, FechaFactura = FechaFactura, MetodoPago = MetodoPago, Observaciones = Observaciones,
        GarantiaDias = GarantiaDias ?? 0, AbonoInicial = AbonoInicial, ReferenciaPago = ReferenciaPago, ObservacionPago = ObservacionPago, FacturaElectronica = FacturaElectronica,
        CodigoDocumentoCliente = CodigoDocumentoCliente, CodigoOrganizacionLegal = CodigoOrganizacionLegal,
        CodigoTributoCliente = CodigoTributoCliente, CodigoMunicipioCliente = CodigoMunicipioCliente,
        ResponsabilidadesCliente = ResponsabilidadesCliente, RazonSocialCliente = RazonSocialCliente,
        NombresCliente = NombresCliente, ApellidosCliente = ApellidosCliente,
        FormaPagoFactus = FormaPagoFactus, MetodoPagoFactus = MetodoPagoFactus,
        FechaVencimiento = FechaVencimiento, Detalles = Detalles
    };
}
