using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Proveedor;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using System.Text.RegularExpressions;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.Constants;


namespace SGAT.Application.Services
{
    public class ProveedorService : IProveedorService
    {
        private readonly IProveedorRepository _proveedorRepo;
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);
        private const string MensajeNitDuplicado = "Ya existe un proveedor con esta identificación.";

        private const RegexOptions OpcionesRegex = RegexOptions.NonBacktracking | RegexOptions.CultureInvariant;

        private static readonly Regex NombreValido = new(
    @"\A" + PatronesValidacionProveedor.Nombre + @"\z",
    RegexOptions.CultureInvariant |
    RegexOptions.NonBacktracking,
    TimeSpan.FromMilliseconds(100));

        private static readonly Regex NitValido = new(
            @"\A" + PatronesValidacionProveedor.Nit + @"\z",
            RegexOptions.CultureInvariant |
            RegexOptions.NonBacktracking,
            TimeSpan.FromMilliseconds(100));

        private static readonly Regex ContactoValido = new(
            @"\A" + PatronesValidacionProveedor.Contacto + @"\z",
            RegexOptions.CultureInvariant |
            RegexOptions.NonBacktracking,
            TimeSpan.FromMilliseconds(100));

        private static readonly Regex TelefonoValido = new(
            @"\A" + PatronesValidacionProveedor.Telefono + @"\z",
            RegexOptions.CultureInvariant |
            RegexOptions.NonBacktracking,
            TimeSpan.FromMilliseconds(100));

        private static readonly Regex DireccionValida = new(
            @"\A" + PatronesValidacionProveedor.Direccion + @"\z",
            RegexOptions.CultureInvariant |
            RegexOptions.NonBacktracking,
            TimeSpan.FromMilliseconds(100));
        public ProveedorService(IProveedorRepository proveedorRepo)
        {
            _proveedorRepo = proveedorRepo;
        }

        public async Task<ProveedorDto?> GetByIdAsync(int id)
        {
            ValidarId(id);

            var proveedor = await _proveedorRepo.GetByIdAsync(id);

            return proveedor is null
                ? null
                : MapToDto(proveedor);
        }

        public async Task<ProveedorDto?> GetByNitAsync(string nit)
        {
            var nitNormalizado = NormalizarNit(nit);

            var proveedor = await _proveedorRepo.GetByNitAsync(nitNormalizado);

            return proveedor is null
                ? null
                : MapToDto(proveedor);
        }

        public async Task<PagedResult<ProveedorDto>> GetPageAsync(ProveedorFiltroDto filtro)
        {
            var filtroValidado = ValidarFiltro(filtro);

            var resultado = await _proveedorRepo.GetPageAsync(filtroValidado);

            return new PagedResult<ProveedorDto>
            {
                Items = resultado.Items
                    .Select(MapToDto)
                    .ToList(),

                TotalCount = resultado.TotalCount,

                ActiveCount = resultado.ActiveCount,

                InactiveCount = resultado.InactiveCount
            };
        }

        public async Task<ProveedorDto> CrearAsync(CrearProveedorDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            // Validar y normalizar los datos.
            var nit = NormalizarNit(dto.Nit);

            var datos = ValidarDatos(
                dto.Nombre,
                dto.Contacto,
                dto.Telefono,
                dto.Email,
                dto.Direccion);

            // Comprobar si la identificación existe.
            if (await _proveedorRepo.NitExisteAsync(nit))
            {
                throw new InvalidOperationException(MensajeNitDuplicado);
            }

            // Construir la entidad con los campos permitidos.
            var proveedor = new Proveedor
            {
                Nombre = datos.Nombre,
                Nit = nit,
                Contacto = datos.Contacto,
                Telefono = datos.Telefono,
                Email = datos.Email,
                Direccion = datos.Direccion,
                Activo = true,
                CreatedAt = DateTime.Now
            };

            // Agregar la entidad al contexto.
            await _proveedorRepo.AddAsync(proveedor);

            try
            {
                // Persistir los cambios en SQL Server.
                var guardado = await _proveedorRepo.SaveChangesAsync();

                if (!guardado)
                {
                    throw new InvalidOperationException(
                        "No fue posible registrar el proveedor.");
                }
            }
            catch (DbUpdateException ex)
                when (DatabaseErrorHelper
                    .IsUniqueConstraintViolation(ex))
            {
                throw new InvalidOperationException(MensajeNitDuplicado, ex);
            }

            return MapToDto(proveedor);
        }

        public async Task<ProveedorDto> ActualizarAsync(int id,ActualizarProveedorDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            ValidarId(id);

            // Validar y normalizar los datos recibidos.
            var datos = ValidarDatos(
                dto.Nombre,
                dto.Contacto,
                dto.Telefono,
                dto.Email,
                dto.Direccion);

            // Recuperar la entidad con seguimiento.
            var proveedor = await _proveedorRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("El proveedor no existe.");

            // Modificar únicamente los campos permitidos.
            proveedor.Nombre = datos.Nombre;
            proveedor.Contacto = datos.Contacto;
            proveedor.Telefono = datos.Telefono;
            proveedor.Email = datos.Email;
            proveedor.Direccion = datos.Direccion;

            // Persistir los cambios detectados por EF Core.
            await _proveedorRepo.SaveChangesAsync();

            return MapToDto(proveedor);
        }

        public Task ActivarAsync(int id) => CambiarEstadoAsync(id, true);

        public Task InactivarAsync(int id) => CambiarEstadoAsync(id, false);

        private static string NormalizarNit(string? nit)
        {
            if (string.IsNullOrWhiteSpace(nit))
            {
                throw new ArgumentException("La identificación del proveedor es obligatoria.");
            }

            if (nit.Length > LimitesValidacion.NitProveedorMaximo)
            {
                throw new ArgumentException(
                    $"La identificación no puede superar los " +
                    $"{LimitesValidacion.NitProveedorMaximo} caracteres.");
            }

            if (nit.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "La identificación contiene caracteres " + "de control no permitidos.");
            }

            var nitLimpio = nit.Trim().ToUpperInvariant();

            if (!NitValido.IsMatch(nitLimpio))
            {
                throw new ArgumentException(
                    "La identificación contiene caracteres " + "o separadores no permitidos.");
            }

            return nitLimpio;
        }
        private static string? ValidarTexto(string? valor,string campo,int longitudMaxima,Regex patron,bool obligatorio = false)
        {
            if (valor is not null && valor.Length > longitudMaxima)
            {
                throw new ArgumentException(
                    $"El campo {campo} no puede superar " + $"los {longitudMaxima} caracteres.");
            }

            if (valor is not null && valor.Any(char.IsControl))
            {
                throw new ArgumentException(
                    $"El campo {campo} contiene " + "caracteres de control no permitidos.");
            }

            var valorLimpio = TextNormalization.CollapseOptional(valor);

            if (valorLimpio is null)
            {
                if (obligatorio)
                {
                    throw new ArgumentException($"El campo {campo} es obligatorio.");
                }

                return null;
            }

            if (!patron.IsMatch(valorLimpio))
            {
                throw new ArgumentException(
                    $"El campo {campo} contiene " + "caracteres no permitidos.");
            }

            return valorLimpio;
        }
        private static string ValidarTelefono(string? telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono))
            {
                throw new ArgumentException(
                    "El teléfono es obligatorio.");
            }

            if (telefono.Length >
                LimitesValidacion.TelefonoProveedorMaximo)
            {
                throw new ArgumentException(
                    $"El teléfono no puede superar los " +
                    $"{LimitesValidacion.TelefonoProveedorMaximo} caracteres.");
            }

            if (telefono.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "El teléfono contiene caracteres no permitidos.");
            }

            var telefonoLimpio = telefono.Trim();

            if (!TelefonoValido.IsMatch(telefonoLimpio))
            {
                throw new ArgumentException(
                    "El teléfono debe contener números y puede " +
                    "incluir el prefijo internacional +, espacios o guiones.");
            }

            var cantidadDigitos = telefonoLimpio.Count(
                c => c >= '0' && c <= '9');

            if (cantidadDigitos < 7 || cantidadDigitos > 15)
            {
                throw new ArgumentException(
                    "El teléfono debe contener entre 7 y 15 dígitos.");
            }

            return telefonoLimpio;
        }
        private static string? ValidarEmail(string? email)
        {
            if (email is not null &&
                email.Length > LimitesValidacion.EmailProveedorMaximo)
            {
                throw new ArgumentException(
                    $"El correo no puede superar los " +
                    $"{LimitesValidacion.EmailProveedorMaximo} caracteres.");
            }

            if (email is not null && email.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "El correo contiene caracteres no permitidos.");
            }

            var emailLimpio = TextNormalization.TrimOptional(email);

            if (emailLimpio is null)
            {
                return null;
            }

            if (!MailAddress.TryCreate(emailLimpio, out var direccion)
                || direccion is null
                || !string.Equals(
                    direccion.Address,
                    emailLimpio,
                    StringComparison.Ordinal)
                || !direccion.Host.Contains('.')
                || emailLimpio.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException(
                    "El correo electrónico no tiene un formato válido.");
            }

            return emailLimpio;
        }

        private static (string Nombre,string? Contacto,string Telefono,string? Email,string? Direccion)
            ValidarDatos(string? nombre,string? contacto,string? telefono,string? email,string? direccion)
        {
            var nombreLimpio = ValidarTexto(nombre,"nombre",LimitesValidacion.NombreProveedorMaximo,NombreValido,obligatorio: true);

            if (nombreLimpio is null || !nombreLimpio.Any(char.IsLetterOrDigit))
            {
                throw new ArgumentException(
                    "El nombre debe contener letras o números.");
            }

            var contactoLimpio = ValidarTexto(contacto,"contacto",LimitesValidacion.ContactoProveedorMaximo,ContactoValido);

            var telefonoLimpio = ValidarTelefono(telefono);

            var emailLimpio = ValidarEmail(email);

            var direccionLimpia = ValidarTexto(direccion,"dirección",LimitesValidacion.DireccionProveedorMaximo,DireccionValida);

            return (nombreLimpio,contactoLimpio,telefonoLimpio,emailLimpio,direccionLimpia);
        }
        private static void ValidarId(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentException(
                    "El identificador del proveedor no es válido.",
                    nameof(id));
            }
        }
        private static ProveedorDto MapToDto(Proveedor proveedor)
        {
            return new ProveedorDto
            {
                IdProveedor = proveedor.IdProveedor,
                Nombre = proveedor.Nombre,
                Nit = proveedor.Nit,
                Contacto = proveedor.Contacto,
                Telefono = proveedor.Telefono,
                Email = proveedor.Email,
                Direccion = proveedor.Direccion,
                Activo = proveedor.Activo,
                CreatedAt = proveedor.CreatedAt
            };
        }
        private static ProveedorFiltroDto ValidarFiltro(ProveedorFiltroDto filtro)
        {
            ArgumentNullException.ThrowIfNull(filtro);

            if (filtro.Termino is not null && filtro.Termino.Length >
                PaginacionProveedor.MaxLongitudBusqueda)
            {
                throw new ArgumentException(
                    $"El término de búsqueda no puede superar " +
                    $"los {PaginacionProveedor.MaxLongitudBusqueda} caracteres.");
            }

            if (filtro.Termino is not null && filtro.Termino.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "El término de búsqueda contiene " +
                    "caracteres no permitidos.");
            }

            var termino = TextNormalization.CollapseOptional(filtro.Termino);

            if (termino is not null && termino.Length < PaginacionProveedor.MinLongitudBusqueda)
            {
                throw new ArgumentException(
                    $"El término de búsqueda debe contener " +
                    $"al menos {PaginacionProveedor.MinLongitudBusqueda} caracteres.");
            }

            return new ProveedorFiltroDto
            {
                Termino = termino,
                Activo = filtro.Activo,

                Pagina = PaginacionProveedor.NormalizarPagina(filtro.Pagina),

                TamanoPagina = PaginacionProveedor.NormalizarTamano(filtro.TamanoPagina)
            };
        }
        private async Task CambiarEstadoAsync(int id,bool activo)
        {
            ValidarId(id);

            var proveedor = await _proveedorRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("El proveedor no existe.");

            // Evitar actualizaciones innecesarias.
            if (proveedor.Activo == activo)
            {
                return;
            }

            // Modificar únicamente el estado.
            proveedor.Activo = activo;

            await _proveedorRepo.SaveChangesAsync();
        }
    }
}