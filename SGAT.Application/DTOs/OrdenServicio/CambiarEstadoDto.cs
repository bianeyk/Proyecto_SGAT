using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.DTOs.OrdenServicio
{
    public class CambiarEstadoDto
    {
        public int IdEstadoServicio { get; set; }
        public string Version { get; set; } = "";
        public string? Comentario { get; set; }
        // Confirma una entrega con trabajo o repuestos cobrables y costo cero.
        public string? MotivoSinCobro { get; set; }
    }
}
