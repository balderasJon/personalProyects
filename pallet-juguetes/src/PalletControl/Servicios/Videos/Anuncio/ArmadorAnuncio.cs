using PalletControl.Servicios.Videos.Identidad;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Servicios.Videos.Anuncio;

/// <summary>Props de la composición «Anuncio» (espejo de video-promos/src/anuncio/tipos.ts › PropsAnuncio).</summary>
public record PropsAnuncio(
    string Formato, int ZonaSuperior, int ZonaInferior, StoryboardAnuncio Storyboard,
    IReadOnlyList<ProductoAnuncio> Productos, IdentidadAnuncio Identidad, AudioAnuncio Audio);

public record ProductoAnuncio(string Id, string Nombre, string Categoria, decimal Precio, decimal? PrecioAnterior, string? TipoPrecioAnterior,
    IReadOnlyList<FotoAnuncio> Fotos);

public record FotoAnuncio(string Id, string Url);

public record AudioAnuncio(string? MusicaPropiaUrl, bool Efectos);

/// <summary>
/// Une un storyboard YA VALIDADO con los datos reales: precio y fotos de la BD, identidad configurada y audio.
/// Lo usan la vista previa del editor (URLs del navegador) y, en la Fase 7, el render (URLs temporales con token).
/// Los precios nunca vienen del storyboard ni del navegador.
/// </summary>
public static class ArmadorAnuncio
{
    public static PropsAnuncio Crear(
        StoryboardAnuncio storyboard, IEnumerable<ProductoVideo> productos, ConfiguracionVideo cfg, FormatoVideo formato,
        Func<FotoVideo, string?> urlFoto, string? logoUrl, string? musicaPropiaUrl)
    {
        var usados = storyboard.Escenas!.Where(e => e.ProductoId is not null).Select(e => e.ProductoId!).ToHashSet();
        var lista = new List<ProductoAnuncio>();
        foreach (var p in productos.Where(p => usados.Contains(p.Id)))
        {
            var (anterior, tipo) = PrecioComparacion(p, cfg);
            var fotos = (p.FotoPrincipal is null ? [] : new[] { p.FotoPrincipal }).Concat(p.FotosAdicionales)
                .Select(f => urlFoto(f) is { } u ? new FotoAnuncio(f.Id, u) : null)
                .Where(f => f is not null).Select(f => f!).ToList();
            lista.Add(new ProductoAnuncio(p.Id, p.Nombre, p.Categoria, p.PrecioAnunciado, anterior, tipo, fotos));
        }
        var musica = cfg.Musica ? musicaPropiaUrl : null;
        // Sin música propia disponible, «propia» se reproduce como la pista del perfil (nunca un archivo inexistente).
        if (storyboard.Musica is { Pista: "propia" } m && musica is null)
            m.Pista = CatalogoCreativo.PerfilPorId(storyboard.Perfil)?.Musica ?? "ninguna";
        if (!cfg.Musica && storyboard.Musica is not null) storyboard.Musica.Pista = "ninguna";
        // Fase 8: los cambios de escena caen en el pulso de la pista (misma copia para la vista previa y el MP4).
        var ritmo = RitmoMusical.Alinear(storyboard);
        return new PropsAnuncio(formato.Id, formato.ZonaSuperior, formato.ZonaInferior, ritmo.Storyboard, lista,
            PropsIdentidad.Crear(cfg, logoUrl), new AudioAnuncio(musica, cfg.Efectos));
    }

    /// <summary>Precio de comparación real (misma regla que el video carrusel): promoción vigente o, si se configuró, el de tiendas.</summary>
    public static (decimal? Anterior, string? Tipo) PrecioComparacion(ProductoVideo p, ConfiguracionVideo cfg) =>
        p.TienePromocion ? (p.PrecioAnterior, "anterior")
        : cfg.MostrarPrecioTiendas && p.PrecioTiendas is not null ? (p.PrecioTiendas, "tiendas")
        : (null, null);
}
