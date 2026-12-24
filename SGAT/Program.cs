using System.Globalization;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.Infrastructure.Seed;
using SGAT.Application.DependencyInjection;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.DependencyInjection;
using SGAT.Web.Middleware;
using SGAT.Infrastructure.Identity;
using SGAT.Web.ModelBinding;
using System.Threading.RateLimiting;
using System.Security.Claims;
using SGAT.Web.Security;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.Services;


var currentDir = Directory.GetCurrentDirectory();
var contentRoot = currentDir;

if (!Directory.Exists(Path.Combine(currentDir, "wwwroot")))
{
    var baseDir = AppContext.BaseDirectory;
    var candidate = Path.GetFullPath(Path.Combine(baseDir, "..", "..", ".."));
    if (Directory.Exists(Path.Combine(candidate, "wwwroot")))
    {
        contentRoot = candidate;
    }
    else if (Directory.Exists(Path.Combine(baseDir, "wwwroot")))
    {
        contentRoot = baseDir;
    }
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot,
    WebRootPath = "wwwroot"
});
// Plazos de garantía. Va antes que las demás fuentes para que cada instalación pueda ajustarlos.
builder.Configuration.Sources.Insert(0, new JsonConfigurationSource
{ Path = "garantias.json", Optional = true, FileProvider = builder.Environment.ContentRootFileProvider });
// Cargar configuración privada únicamente en desarrollo.
if (builder.Environment.IsDevelopment())
{
    builder.Configuration
        .AddJsonFile("appsettings.Local.json",optional: true,reloadOnChange: false)
        .AddEnvironmentVariables()
        .AddCommandLine(args);
}
// Cultura de FORMATO: punto (.) como separador decimal, sin importar la
// configuración regional del sistema. Evita el error de parseo en [Range]
// (por ejemplo "0.01") y en el binding de decimales desde <input type="number">.
// La cultura de INTERFAZ se deja en el idioma del sistema (español).
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("es-MX");

// 1. REGISTRAR CAPA DE INFRAESTRUCTURA / PERSISTENCIA (Repositorios y DB)
builder.Services.AddInfrastructure(builder.Configuration); 

// 2. REGISTRAR CAPA DE APLICACIÓN (Tus servicios)
builder.Services.AddApplication();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IGarantiasContexto, GarantiasContextoWeb>();


//	Registrar el Servicio de Identity (Dependency Injection)
builder.Services
    .AddIdentity<ApplicationUser, ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<SpanishIdentityErrorDescriber>();
//determina cuánto tiempo será válido un token antes de expirar
builder.Services.Configure<DataProtectionTokenProviderOptions>(
    options =>
    {
        options.TokenLifespan = TimeSpan.FromHours(1);
    });
// Controla la frecuencia de las solicitudes HTTP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.OnRejected =
        RateLimitRejectionHandler.HandleAsync;

    // Login: 5 solicitudes por minuto por IP.
    options.AddPolicy(RateLimitPolicies.Login, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Recuperación: 3 solicitudes cada 10 minutos por IP.
    options.AddPolicy(RateLimitPolicies.ForgotPassword, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Restablecimiento: 5 solicitudes cada 10 minutos por IP.
    options.AddPolicy(RateLimitPolicies.ResetPassword, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Cambio de contraseña: 5 solicitudes cada 10 minutos
    // por usuario autenticado.
    options.AddPolicy(RateLimitPolicies.CambiarPassword, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Búsquedas: 30 solicitudes por minuto por usuario.
    options.AddPolicy(RateLimitPolicies.Search, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.Configure<IdentityOptions>(options =>
{
    // Política de contraseñas
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 4;

    // Bloqueo por intentos fallidos
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;

    // Usuarios únicos
    options.User.RequireUniqueEmail = true;

    // Confirmación de correo (controlada por configuración):
    // Para permitir iniciar sesión con correos sin confirmar (ej. en desarrollo),
    // cambia "SGAT:RequireConfirmedEmail" a false en appsettings.Development.json
    // (o en appsettings.json para producción). En true exige correo confirmado.
    options.SignIn.RequireConfirmedEmail =
        builder.Configuration.GetValue<bool>("SGAT:RequireConfirmedEmail");
});

// Configurar la validación del Security Stamp  autenticada procesada por la cookie correspondiente.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

//configurar la ruta de login. opciones de seguridad y duración de la cookie.
builder.Services.ConfigureApplicationCookie(options =>
{
    // Ruta a la que se redirige a un usuario no autenticado
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
});

// Add services to the container.
builder.Services.AddHttpClient<IFactusService, FactusService>(cliente =>
{
    cliente.BaseAddress = new Uri(builder.Configuration.GetValue<bool>("Factus:Produccion")
        ? "https://api.factus.com.co/"
        : "https://api-sandbox.factus.com.co/");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

builder.Services.AddHttpClient<IFactusAuthService, FactusAuthService>(cliente =>
{
    cliente.BaseAddress = new Uri(builder.Configuration.GetValue<bool>("Factus:Produccion")
        ? "https://api.factus.com.co/"
        : "https://api-sandbox.factus.com.co/");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new StringTrimmingModelBinderProvider());

    // El runtime de .NET no incluye los mensajes del framework en español,
    var mensajes = options.ModelBindingMessageProvider;

    mensajes.SetAttemptedValueIsInvalidAccessor(
        (valor, campo) => string.IsNullOrEmpty(valor)
            ? $"El campo {campo} es obligatorio."
            : $"El valor '{valor}' no es válido para {campo}.");
    mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(
        valor => $"El valor '{valor}' no es válido.");
    mensajes.SetUnknownValueIsInvalidAccessor(
        campo => $"El valor indicado no es válido para {campo}.");
    mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(
        () => "El valor indicado no es válido.");
    mensajes.SetValueIsInvalidAccessor(
        valor => $"El valor '{valor}' no es válido.");
    mensajes.SetValueMustNotBeNullAccessor(
        campo => $"El campo {campo} es obligatorio.");
    mensajes.SetValueMustBeANumberAccessor(
        campo => $"El campo {campo} debe ser un número.");
    mensajes.SetNonPropertyValueMustBeANumberAccessor(
        () => "El campo debe ser un número.");
    mensajes.SetMissingBindRequiredValueAccessor(
        campo => $"Falta un valor para {campo}.");
    mensajes.SetMissingKeyOrValueAccessor(
        () => "Se requieren la clave y el valor.");
    mensajes.SetMissingRequestBodyRequiredValueAccessor(
        () => "Se requiere el cuerpo de la solicitud.");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // El valor HSTS por defecto es de 30 días.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseMiddleware<SecurityHeadersMiddleware>();

// Un error sin contenido muestra una página de SGAT y conserva su código. La API responde igual que antes.
app.UseWhen(
    contexto => !contexto.Request.Path.StartsWithSegments("/api")
        && contexto.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase),
    paginas => paginas.UseStatusCodePagesWithReExecute("/Home/Estado/{0}"));

app.UseStaticFiles();
app.UseRouting();

// Autenticación
app.UseAuthentication();

// El rate limiting se ejecuta después de autenticación para que las políticas
// puedan identificar al usuario autenticado. Las acciones anónimas siguen
// utilizando la dirección IP como partición.
app.UseRateLimiter();

// Comprobar que el usuario y su rol sigan activos.
app.UseMiddleware<ValidarEstadoUsuarioMiddleware>();

// Autorización
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.MapControllers();

////Using para registro de roles
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    // 1. Obtenemos los dos managers necesarios
    var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    // 2. Ejecutamos primero los roles (Obligatorio)
    await SeedRoles.SeedAsync(roleManager);

    // 3. Ejecutamos el administrador inicial
    var adminEmail = builder.Configuration[
     "SGAT:Admin:Email"];

    var adminPassword = builder.Configuration[
        "SGAT:Admin:Password"];

    await SeedRoles.SeedAdminAsync(
    userManager,
    roleManager,
    adminEmail,
    adminPassword);

    var dbContext = services.GetRequiredService<ApplicationDbContext>();
    await SeedEstadosServicio.SeedAsync(dbContext);
    await SeedCategoriasDispositivo.SeedAsync(dbContext);
}


//Ejucuta
app.Run();

