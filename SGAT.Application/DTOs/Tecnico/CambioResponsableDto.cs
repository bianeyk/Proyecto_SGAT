namespace SGAT.Application.DTOs.Tecnico;

public sealed record CambioResponsableDto(int OrdenId, string Version);

public sealed record ReevaluarOrdenDto(int OrdenId, string Version, string? Motivo);

// Lo que ya existe alrededor de una orden y condiciona liberarla o reevaluarla.
// Reservar, instalar y retirar repuestos todavía no tiene pantallas: se comprueba lo que haya en las tablas.
public sealed record IntervencionOrdenDto(
    bool TieneNotas, bool FueReasignada, bool TieneRepuestos, bool TieneServicios, bool TieneCobros,
    bool TieneGarantiaAbierta, bool TieneGarantiaResuelta);
