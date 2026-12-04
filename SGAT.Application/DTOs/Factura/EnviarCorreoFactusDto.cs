using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Factura;

public sealed record EnviarCorreoFactusDto([Required, EmailAddress] string Email);
