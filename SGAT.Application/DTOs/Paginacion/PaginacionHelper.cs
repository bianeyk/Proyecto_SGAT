namespace SGAT.Application.DTOs.Paginacion
{
    public static class PaginacionHelper
    {
        public const int PaginaMinima = 1;
        public const int PaginaMaxima = 10_000;
        public const int TamanoPredeterminado = 25;

        public static int NormalizarPagina(int pagina)
        {
            return Math.Clamp(
                pagina,
                PaginaMinima,
                PaginaMaxima);
        }

        // Una página que ya no existe lleva a la última, en vez de mostrar una lista vacía.
        public static int PaginaExistente(int pagina, int total) =>
            Math.Clamp(pagina, PaginaMinima, Math.Max(PaginaMinima, (total + TamanoPredeterminado - 1) / TamanoPredeterminado));

        public static int NormalizarTamano(int tamano)
        {
            return tamano is 10 or 25 or 50 or 100
                ? tamano
                : TamanoPredeterminado;
        }
    }
}
