using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.OrdenServicio;

public static class EstadoRepuestoTexto
{
    public static string Texto(this EstadoOrdenServicioProductoEnum estado) => estado switch
    {
        EstadoOrdenServicioProductoEnum.RESERVADO => "Reservado, sin instalar",
        EstadoOrdenServicioProductoEnum.INSTALADO => "Instalado",
        EstadoOrdenServicioProductoEnum.ENTREGADO => "Entregado con el equipo",
        EstadoOrdenServicioProductoEnum.CANCELADO => "Liberado",
        _ => "Apartado por defecto"
    };
}
