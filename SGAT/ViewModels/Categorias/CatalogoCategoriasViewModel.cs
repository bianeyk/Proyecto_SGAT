namespace SGAT.Web.ViewModels.Categorias;

public sealed record FilaCategoria(int Id, string Nombre, string? Descripcion, bool Activo);
public sealed record CatalogoCategoriasViewModel(string Tipo, string? Termino, int Pagina,
    IReadOnlyList<FilaCategoria> Filas, int Total, int Activas, int Inactivas);
