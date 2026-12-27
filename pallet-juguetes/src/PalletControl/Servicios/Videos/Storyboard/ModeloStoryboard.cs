namespace PalletControl.Servicios.Videos.Storyboard;

/*  Storyboard de un anuncio (versión 1). Es el contrato entre el motor creativo, el editor, la vista previa y el render.
    Solo contiene identificadores del catálogo (CatalogoCreativo), ids reales de productos y fotos, y textos cortos.
    No contiene precios, URLs ni estilos: el precio y las fotos los pone el backend desde la BD, y el aspecto lo pone la
    identidad visual configurada. Las propiedades son anulables porque el documento puede venir de una fuente no confiable
    (el modelo o el navegador); el validador revisa todo. */

public class StoryboardAnuncio
{
    public int Version { get; set; } = CatalogoCreativo.Version;
    /// <summary>producto_individual o carrusel.</summary>
    public string? TipoAnuncio { get; set; }
    /// <summary>explosivo, cinematico, divertido o premium.</summary>
    public string? Perfil { get; set; }
    /// <summary>Nombre corto de la propuesta (lo muestra el editor; no aparece en el video).</summary>
    public string? Titulo { get; set; }
    /// <summary>Duración total en segundos. El validador la recalcula a partir de las escenas y las transiciones.</summary>
    public decimal DuracionSeg { get; set; }
    public MusicaStoryboard? Musica { get; set; }
    public List<EscenaStoryboard>? Escenas { get; set; }
    public LlamadoAccion? Cta { get; set; }
}

public class MusicaStoryboard
{
    public string? Pista { get; set; }
    /// <summary>0 a 1.</summary>
    public decimal Volumen { get; set; } = 0.35m;
}

public class EscenaStoryboard
{
    /// <summary>Identificador único dentro del storyboard (permite editar o regenerar una sola escena).</summary>
    public string? Id { get; set; }
    /// <summary>hook, exhibicion, detalle, precio, llamado o cierre_marca.</summary>
    public string? Tipo { get; set; }
    public decimal DuracionSeg { get; set; }
    /// <summary>Id real del producto (obligatorio en exhibicion, detalle y precio).</summary>
    public string? ProductoId { get; set; }
    /// <summary>Id real de una foto original de ese producto (producto_imagenes.Id).</summary>
    public string? FotoId { get; set; }
    public string? TextoPrincipal { get; set; }
    public string? TextoSecundario { get; set; }
    public string? AnimacionTexto { get; set; }
    public string? Entrada { get; set; }
    public string? Salida { get; set; }
    public string? Camara { get; set; }
    /// <summary>Transición hacia la escena siguiente (se ignora en la última).</summary>
    public string? Transicion { get; set; }
    public List<string>? Efectos { get; set; }
    public List<string>? Sonidos { get; set; }
}

public class LlamadoAccion
{
    public string? Texto { get; set; }
    public string? TextoSecundario { get; set; }
    /// <summary>whatsapp, telefono, mensaje_directo o ninguno.</summary>
    public string? Canal { get; set; }
}

/// <summary>Datos reales con los que se valida un storyboard (vienen de la BD y de la identidad configurada, nunca del modelo).</summary>
public record ContextoValidacion(IReadOnlyDictionary<string, ProductoContexto> Productos, IReadOnlySet<string> CanalesConfigurados);

/// <summary>Lo que se sabe de un producto para validar textos y fotos.</summary>
public record ProductoContexto(string Id, string Nombre, string Descripcion, string Categoria, decimal PrecioAnunciado,
    bool TienePrecioComparacion, IReadOnlySet<string> FotoIds, string? FotoPrincipal = null, string Marca = "");

public record ProblemaStoryboard(string Ruta, string Mensaje);

public record ResultadoValidacion(bool Valido, IReadOnlyList<ProblemaStoryboard> Errores, IReadOnlyList<ProblemaStoryboard> Avisos,
    StoryboardAnuncio? Normalizado);
