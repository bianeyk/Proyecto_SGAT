namespace SGAT.Application.Constants
{
    public static class PaginacionProveedor
    {
        public const int PaginaMinima = 1;
        public const int PaginaMaxima = 10_000;

        public const int TamanoPredeterminado = 25;
        public const int TamanoMaximo = 100;

        public const int MinLongitudBusqueda = 2;
        public const int MaxLongitudBusqueda = 100;

        public static IReadOnlyList<int> TamanosPermitidos { get; } = Array.AsReadOnly(new[] { 10, 25, 50, 100 });

        public static int NormalizarPagina(int pagina)
        {
            return Math.Clamp(
                pagina,
                PaginaMinima,
                PaginaMaxima);
        }

        public static int NormalizarTamano(int tamano)
        {
            return TamanosPermitidos.Contains(tamano)
                ? tamano
                : TamanoPredeterminado;
        }
    }
}