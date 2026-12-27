namespace PalletControl.Servicios.Videos;

/*  Generador de videos promocionales — modelos compartidos.
    Todo dato de producto (nombre, precio, foto, existencias) sale de la BD existente en cada consulta;
    este módulo nunca guarda ni modifica productos ni precios. Lo único propio del módulo (configuración de marca,
    destacados e historial de videos) vive en datos/videos, fuera del esquema de la base de datos. */

public static class Modalidades
{
    public const string General = "general";
    public const string Categoria = "categoria";
    public const string Seleccion = "seleccion";
    public const string Ofertas = "ofertas";
    public const string Novedades = "novedades";
    /// <summary>Anuncio publicitario por escenas (editor de la Fase 6). No es una modalidad de selección del carrusel.</summary>
    public const string Anuncio = "anuncio";
    public static readonly string[] Todas = [General, Categoria, Seleccion, Ofertas, Novedades];

    public static string Nombre(string m) => m switch
    {
        General => "Video general",
        Categoria => "Video por categoría",
        Seleccion => "Productos seleccionados",
        Ofertas => "Video de ofertas",
        Novedades => "Video de novedades",
        Anuncio => "Anuncio publicitario",
        _ => m,
    };
}

/// <summary>Formato de exportación. Todos son MP4 H.264, 30 FPS, 1080 × 1920 (9:16); cambian las zonas seguras de cada app.</summary>
public record FormatoVideo(string Id, string Nombre, string Composicion, int ZonaSuperior, int ZonaInferior);

public static class FormatosVideo
{
    public const int Ancho = 1080, Alto = 1920, Fps = 30;
    public const string Codec = "h264";

    // Zonas seguras en píxeles (arriba / abajo) donde cada app dibuja sus controles; textos y precios quedan fuera de ellas.
    public static readonly FormatoVideo[] Todos =
    [
        new("instagram_stories", "Instagram Stories", "InstagramStories", 250, 340),
        new("instagram_reels", "Instagram Reels", "InstagramReels", 220, 420),
        new("tiktok", "TikTok", "TikTok", 200, 480),
        new("facebook_reels", "Facebook Reels", "FacebookReels", 220, 420),
        new("whatsapp_status", "WhatsApp Status", "WhatsAppStatus", 200, 300),
    ];

    public static FormatoVideo? Buscar(string? id) => Todos.FirstOrDefault(f => f.Id == id);
}

/// <summary>Motivos por los que un juguete no entra a un video.</summary>
public static class MotivosExclusion
{
    public const string SinFoto = "sin_foto";
    public const string SinPrecio = "sin_precio";
    public const string Retirado = "retirado";
    public const string Agotado = "agotado";

    public static string Texto(string m) => m switch
    {
        SinFoto => "Sin fotografía válida",
        SinPrecio => "Sin precio de venta",
        Retirado => "Retirado de la venta",
        Agotado => "Agotado o sin piezas vendibles",
        _ => m,
    };
}

public record FotoVideo(string Id, string Archivo, bool Principal, string Origen);

/// <summary>
/// Juguete tal como está en la BD, con lo necesario para el video.
/// Precio = productos.PrecioObjetivo (el «precio de venta» de la aplicación).
/// PrecioPromocional / PrecioAnterior = precios_producto vigente (Promocional / Sugerido) de la plataforma configurada, si existe.
/// PrecioTiendas = productos.PrecioMexico, solo cuando es mayor que el precio de venta (referencia de tiendas, no «precio anterior»).
/// </summary>
public record ProductoVideo(
    string Id, string Codigo, string Nombre, string Descripcion, string Categoria, string Marca,
    decimal Precio, decimal? PrecioPromocional, decimal? PrecioAnterior, decimal? PrecioTiendas,
    FotoVideo? FotoPrincipal, IReadOnlyList<FotoVideo> FotosAdicionales,
    int Disponibles, string EstadoComercial, DateOnly? FechaIngreso, DateTime CreadoUtc, bool Destacado,
    IReadOnlyList<string> Motivos)
{
    /// <summary>Precio que se anuncia: el promocional cuando existe; si no, el de venta.</summary>
    public decimal PrecioAnunciado => PrecioPromocional ?? Precio;
    public bool TienePromocion => PrecioPromocional is not null && PrecioAnterior is not null;
    public DateOnly FechaAlta => FechaIngreso ?? DateOnly.FromDateTime(CreadoUtc.ToLocalTime());
}

public record SolicitudSeleccion(
    string? Modalidad,
    string? Categoria = null,
    List<string>? Ids = null,
    bool SoloDestacados = false,
    bool ExcluirAgotados = true,
    string? Orden = null,
    int? Limite = null,
    int? DiasNovedades = null);

public record Descartado(string Id, string Nombre, IReadOnlyList<string> Motivos);

public record ResultadoSeleccion(string Modalidad, IReadOnlyList<ProductoVideo> Productos, IReadOnlyList<Descartado> Descartados, IReadOnlyList<string> Avisos);

/// <summary>Configuración propia del módulo de videos (datos/videos/configuracion.json).</summary>
public class ConfiguracionVideo
{
    public string NombreComercial { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string WhatsApp { get; set; } = "";
    public string Facebook { get; set; } = "";
    public string Instagram { get; set; } = "";
    public string TikTok { get; set; } = "";
    /// <summary>Nombre del archivo del logotipo en datos/videos/marca (null = sin logotipo).</summary>
    public string? Logo { get; set; }
    public string TextoIntro { get; set; } = "¡DESCUBRE NUESTRAS PROMOCIONES!";
    public string CierreTitulo { get; set; } = "¡ENCUENTRA TU FAVORITO!";
    public string CierreLinea1 { get; set; } = "Consulta disponibilidad y precios.";
    public string CierreLinea2 { get; set; } = "¡Envíanos un mensaje y haz tu pedido!";
    public bool Musica { get; set; } = true;
    /// <summary>Archivo de música propio en datos/videos/audio (null = la pista incluida, generada por el proyecto y libre de derechos).</summary>
    public string? MusicaArchivo { get; set; }
    public decimal VolumenMusica { get; set; } = 0.35m;
    public bool Efectos { get; set; } = true;
    /// <summary>Mostrar el precio de tiendas (productos.PrecioMexico) tachado cuando es mayor que el precio de venta.</summary>
    public bool MostrarPrecioTiendas { get; set; } = true;
    /// <summary>Código de plataforma cuyo precio promocional vigente (precios_producto) se usa. Vacío = no se usan.</summary>
    public string PlataformaPrecios { get; set; } = "";
    public decimal SegundosPorProducto { get; set; } = 3m;
    public int MaxProductos { get; set; } = 40;
    /// <summary>Juguetes destacados (ids reales de productos).</summary>
    public List<string> Destacados { get; set; } = [];
    /// <summary>Identidad visual de los anuncios (Fase 5). Las configuraciones anteriores sin este bloque usan los valores predeterminados.</summary>
    public Identidad.IdentidadVisual Identidad { get; set; } = new();
}

/// <summary>Un video generado (datos/videos/historial.json). Guarda una copia de nombre y precio solo como registro de lo que se publicó.</summary>
public class RegistroVideo
{
    public string Id { get; set; } = "";
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
    public DateTime? TerminadoUtc { get; set; }
    public string Usuario { get; set; } = "";
    public string Modalidad { get; set; } = "";
    public string? Categoria { get; set; }
    public string Formato { get; set; } = "";
    public bool VistaPrevia { get; set; }
    /// <summary>en_cola, renderizando, listo, error o cancelado.</summary>
    public string Estado { get; set; } = "en_cola";
    public decimal Progreso { get; set; }
    public string Etapa { get; set; } = "";
    public string? Error { get; set; }
    public string? Archivo { get; set; }
    public long Bytes { get; set; }
    public decimal DuracionSeg { get; set; }
    public List<ProductoRegistro> Productos { get; set; } = [];
    /// <summary>Título del anuncio publicitario (solo modalidad «anuncio»).</summary>
    public string? Titulo { get; set; }
    /// <summary>Revisiones de calidad (Fase 7): las previas a exportar y la verificación del archivo terminado.</summary>
    public List<Calidad.RevisionCalidad>? Calidad { get; set; }
}

public record ProductoRegistro(string Id, string Nombre, decimal Precio);
