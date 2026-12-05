namespace Reservas.Application.Listados;

/// <summary>Resultado paginado de un listado. Tolera valores fuera de rango (página 0, ítems nulos, etc.).</summary>
public sealed class Pagina<T>
{
    public Pagina(IReadOnlyList<T>? items, int paginaActual, int tamanoPagina, int totalRegistros)
    {
        Items = items ?? Array.Empty<T>();
        TamanoPagina = tamanoPagina < 1 ? 1 : tamanoPagina;
        TotalRegistros = totalRegistros < 0 ? 0 : totalRegistros;
        PaginaActual = PaginaValida(paginaActual, TamanoPagina, TotalRegistros);
    }

    public IReadOnlyList<T> Items { get; }
    public int PaginaActual { get; }
    public int TamanoPagina { get; }
    public int TotalRegistros { get; }

    public int TotalPaginas => TotalPaginasPara(TamanoPagina, TotalRegistros);
    public bool HayAnterior => PaginaActual > 1;
    public bool HaySiguiente => PaginaActual < TotalPaginas;

    /// <summary>Posición del primer registro mostrado (0 si no hay registros).</summary>
    public int Desde => TotalRegistros == 0 ? 0 : (PaginaActual - 1) * TamanoPagina + 1;

    /// <summary>Posición del último registro mostrado (0 si no hay registros).</summary>
    public int Hasta => TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);

    public static int TotalPaginasPara(int tamano, int total)
    {
        if (tamano < 1) tamano = 1;
        return total <= 0 ? 1 : (total + tamano - 1) / tamano;
    }

    /// <summary>Ajusta la página solicitada al rango existente [1, TotalPaginas].</summary>
    public static int PaginaValida(int pagina, int tamano, int total)
        => Math.Clamp(pagina, 1, TotalPaginasPara(tamano, total));

    public static Pagina<T> Vacia(int tamano = 10) => new(Array.Empty<T>(), 1, tamano, 0);
}
