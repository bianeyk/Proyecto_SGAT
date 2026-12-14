using Microsoft.Extensions.DependencyInjection;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Services;
using SGAT.Application.Services.Garantias;


namespace SGAT.Application.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IUsuarioService, UsuarioService>();
            services.AddScoped<IRolService, RolService>();
            services.AddScoped<IClienteService, ClienteService>();
            IServiceCollection serviceCollection = services.AddScoped<IEquipoService, EquipoService>();
            services.AddScoped<ICategoriaDispositivoService, CategoriaDispositivoService>();
            services.AddScoped<IProductoService, ProductoService>();
            services.AddScoped<IMarcaService, MarcaService>();
            services.AddScoped<ICatalogoServiciosService, CatalogoServiciosService>();
            services.AddScoped<ICategoriaProductoService, CategoriaProductoService>();
            services.AddScoped<ITecnicoService, TecnicoService>();
            services.AddScoped<IOrdenServicioService, OrdenServicioService>();
            services.AddScoped<IFacturaService, FacturaService>();
            services.AddScoped<IVinculoOrdenFactura, VinculoOrdenFactura>();
            services.AddScoped<IPagosFacturaService, PagosFacturaService>();
            services.AddScoped<ICobrosFactura, Services.Cartera.CobrosFactura>();
            services.AddScoped<ICarteraService, Services.Cartera.CarteraService>();
            services.AddScoped<IEscritorInventario, Services.Inventario.EscritorInventario>();
            services.AddScoped<ICompraService, Services.Inventario.CompraService>();
            services.AddScoped<IVentaUnidades, Services.Inventario.VentaUnidades>();
            services.AddScoped<ICoberturasOrden, CoberturasOrden>();
            services.AddSingleton<IPoliticaGarantia, PoliticaGarantia>();
            services.AddScoped<IRepuestosOrden, Services.Inventario.RepuestosOrden>();
            services.AddScoped<IExistenciasService, Services.Inventario.ExistenciasService>();
            services.AddScoped<IUnidadesInventarioService, Services.Inventario.UnidadesInventarioService>();
            services.AddScoped<IProveedorService, ProveedorService>();
            services.AddScoped<IGestionGarantiasService, GestionGarantiasService>();
            services.AddScoped<ConsultaGarantiasService>();
            services.AddScoped<IEmpresaService, EmpresaService>();
            //services.AddScoped<IOrdenServicioService, OrdenServicioService>();// Falta implementación
            // services.AddScoped<IPasswordHasher, PasswordHasher>(); // Falta implementación

            return services;
        }
    }
}
