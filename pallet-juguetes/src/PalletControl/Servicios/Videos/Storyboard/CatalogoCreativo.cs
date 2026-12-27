namespace PalletControl.Servicios.Videos.Storyboard;

/*  Catálogo controlado del storyboard (fuente única de verdad).
    El motor creativo (Claude o reglas) solo puede elegir identificadores de estas listas; el validador rechaza cualquier otro
    valor y el renderizador (Remotion) solo sabe dibujar estos identificadores. Ningún texto del modelo se ejecuta.
    Copia para TypeScript (generada): video-promos/src/storyboard/catalogo.ts; una prueba verifica que coincidan. */

/// <summary>Elemento del catálogo: identificador estable, nombre para la interfaz y finalidad visual.</summary>
public record ElementoCatalogo(string Id, string Nombre, string Finalidad);

/// <summary>Reglas de un tipo de escena.</summary>
public record TipoEscena(
    string Id, string Nombre, string Componente, string Finalidad,
    decimal DuracionMin, decimal DuracionMax,
    bool RequiereProducto, bool RequiereFoto,
    bool TextoPrincipalObligatorio, int MaxTextoPrincipal, int MaxTextoSecundario);

/// <summary>Transición entre escenas; la duración se traslapa con la escena siguiente.</summary>
public record Transicion(string Id, string Nombre, string Finalidad, decimal DuracionSeg);

/// <summary>Pista de música; el tempo permite alinear cortes y efectos al ritmo.</summary>
public record PistaMusica(string Id, string Nombre, string Finalidad, int Bpm);

/// <summary>Perfil creativo: preferencias que usa el motor creativo (no restringen al validador).</summary>
public record PerfilCreativo(
    string Id, string Nombre, string Descripcion, string Musica, int Intensidad,
    string[] Transiciones, string[] Entradas, string[] Camaras, string[] Efectos, string[] AnimacionesTexto);

public static class CatalogoCreativo
{
    public const int Version = 1;
    public const int Fps = 30;
    public const int MaxEscenas = 14;
    public const int MaxEfectosPorEscena = 2;
    public const int MaxSonidosPorEscena = 2;
    public const decimal DuracionMinTotal = 6m, DuracionMaxTotal = 60m;
    public const int MaxTextoCta = 32, MaxTextoCtaSecundario = 60;

    public static readonly ElementoCatalogo[] TiposAnuncio =
    [
        new("producto_individual", "Producto individual", "Un juguete contado con varias escenas: hook, exhibición, detalle, precio y llamado."),
        new("carrusel", "Carrusel de productos", "Varios juguetes en secuencia con un hook y un cierre comunes."),
    ];

    public static readonly TipoEscena[] TiposEscena =
    [
        new("hook", "Gancho inicial", "HookScene", "Detener el scroll en el primer segundo con una frase corta y un golpe visual.", 1.2m, 3m, false, false, true, 32, 48),
        new("exhibicion", "Exhibición del producto", "ProductShowcaseScene", "Presentar el juguete completo, con su foto original como protagonista.", 2m, 5m, true, true, true, 40, 60),
        new("detalle", "Detalle del producto", "ProductDetailScene", "Mostrar una característica real tomada de la descripción del juguete.", 2m, 5m, true, true, true, 40, 70),
        new("precio", "Revelado de precio", "PriceRevealScene", "Revelar el precio de la base de datos con énfasis; el precio nunca lo escribe el modelo.", 1.5m, 4m, true, true, false, 32, 40),
        new("llamado", "Llamado a la acción", "CallToActionScene", "Indicar qué hacer ahora (escribir, llamar, pedir) con los canales configurados.", 1.5m, 4m, false, false, true, 32, 60),
        new("cierre_marca", "Cierre de marca", "BrandOutroScene", "Firmar el anuncio con la identidad visual configurada (logo, nombre, contacto).", 1.5m, 4m, false, false, false, 32, 48),
    ];

    public static readonly ElementoCatalogo[] Entradas =
    [
        new("aparecer", "Aparecer", "Entrada suave para escenas calmadas o elegantes."),
        new("deslizar_arriba", "Deslizar desde abajo", "Dirige la mirada hacia el centro del encuadre."),
        new("deslizar_lado", "Deslizar lateral", "Da sensación de avance entre productos."),
        new("escala_rebote", "Escala con rebote", "Impacto lúdico; ideal para perfiles explosivo y divertido."),
        new("revelado_mascara", "Revelado con máscara", "Descubre el producto como una cortina; crea expectativa."),
        new("enfoque", "Desenfoque a enfoque", "Entrada cinematográfica que dirige la atención al producto."),
    ];

    public static readonly ElementoCatalogo[] Salidas =
    [
        new("ninguna", "Sin salida", "La transición se encarga del cambio."),
        new("desvanecer", "Desvanecer", "Salida suave."),
        new("deslizar_arriba", "Deslizar hacia arriba", "Continúa el movimiento hacia la siguiente escena."),
        new("deslizar_lado", "Deslizar lateral", "Empuja la escena fuera del encuadre."),
        new("escala_salida", "Reducir", "Cierra la escena hacia el centro."),
    ];

    public static readonly ElementoCatalogo[] Camaras =
    [
        new("estatica", "Estática", "Para leer textos largos sin distracción."),
        new("zoom_in", "Acercamiento", "Aumenta la tensión y la atención sobre el producto."),
        new("zoom_out", "Alejamiento", "Revela el producto completo."),
        new("paneo_horizontal", "Paneo horizontal", "Recorre fotos anchas sin recortarlas."),
        new("paneo_vertical", "Paneo vertical", "Recorre fotos altas sin recortarlas."),
        new("parallax", "Parallax", "Separa producto y fondo en capas para dar profundidad."),
    ];

    public static readonly Transicion[] Transiciones =
    [
        new("corte", "Corte", "Cambio seco al ritmo de la música.", 0m),
        new("fundido", "Fundido", "Cambio suave para perfiles cinemático y premium.", 0.5m),
        new("deslizar", "Deslizar", "Avance continuo entre escenas.", 0.45m),
        new("barrido", "Barrido diagonal", "Cambio enérgico con dirección.", 0.45m),
        new("zoom", "Zoom de paso", "Atraviesa la escena hacia la siguiente; alta energía.", 0.4m),
        new("destello", "Destello", "Flash blanco breve que marca un golpe de ritmo.", 0.3m),
        new("circular", "Revelado circular", "Abre la siguiente escena desde el centro.", 0.5m),
    ];

    /// <summary>Efectos visuales con finalidad (biblioteca de Motion Graphics). Máximo 2 por escena para no saturar.</summary>
    public static readonly ElementoCatalogo[] Efectos =
    [
        new("destellos", "Destellos", "Brillos puntuales que señalan lo importante."),
        new("particulas", "Partículas", "Movimiento ambiental suave que da vida al fondo."),
        new("confeti", "Confeti", "Celebración; refuerza el revelado de precio o el cierre."),
        new("rayos", "Rayos de impacto", "Golpe visual en el momento de aparición."),
        new("explosion_comic", "Explosión tipo cómic", "Marco llamativo detrás del producto o del precio."),
        new("brillo_barrido", "Brillo en barrido", "Reflejo que cruza el producto o el precio; sensación de calidad."),
        new("fondo_dinamico", "Fondo dinámico", "Degradado en movimiento con los colores de la identidad."),
        new("profundidad", "Profundidad", "Sombra y desenfoque de fondo que separan el producto."),
        new("luces_bokeh", "Luces bokeh", "Luces desenfocadas; atmósfera cinematográfica o premium."),
        new("lineas_velocidad", "Líneas de velocidad", "Dinamismo para vehículos y acción."),
        new("anillo_pulso", "Anillo de pulso", "Llama la atención hacia un botón o el llamado a la acción."),
        new("vineta", "Viñeta", "Oscurece los bordes y concentra la mirada al centro."),
    ];

    public static readonly ElementoCatalogo[] AnimacionesTexto =
    [
        new("palabra_a_palabra", "Palabra por palabra", "Ritmo de lectura natural para frases de gancho."),
        new("rebote", "Rebote", "Texto lúdico y enérgico."),
        new("mascara", "Revelado con máscara", "Texto que emerge de una línea; elegante."),
        new("maquina", "Máquina de escribir", "Suspenso y curiosidad."),
        new("aparecer", "Aparecer", "Lectura inmediata sin distracción."),
    ];

    public static readonly PistaMusica[] Musica =
    [
        new("energica", "Enérgica", "Ritmo rápido para el perfil explosivo.", 128),
        new("cinematica", "Cinemática", "Pulso amplio y creciente.", 90),
        new("alegre", "Alegre", "Melodía juguetona para el perfil divertido.", 120),
        new("elegante", "Elegante", "Ritmo pausado y limpio para el perfil premium.", 100),
        new("propia", "Pista propia", "La música subida por el usuario (con licencia comercial).", 120),
        new("ninguna", "Sin música", "Solo efectos de sonido.", 120),
    ];

    public static readonly ElementoCatalogo[] Sonidos =
    [
        new("whoosh", "Whoosh", "Acompaña transiciones y entradas rápidas."),
        new("pop", "Pop", "Aparición de un elemento (precio, etiqueta)."),
        new("destello", "Destello", "Brillo o revelado."),
        new("tada", "Tada", "Celebración en el cierre."),
        new("impacto", "Impacto", "Golpe grave en el gancho o el precio."),
        new("clic", "Clic", "Botón o llamado a la acción."),
        new("subida", "Subida", "Tensión creciente antes de un revelado."),
    ];

    public static readonly ElementoCatalogo[] CanalesCta =
    [
        new("whatsapp", "WhatsApp", "Usa el WhatsApp configurado en la identidad."),
        new("telefono", "Teléfono", "Usa el teléfono configurado."),
        new("mensaje_directo", "Mensaje directo", "Invita a escribir por la red social donde se publica."),
        new("ninguno", "Sin canal", "Solo el texto del llamado."),
    ];

    public static readonly PerfilCreativo[] Perfiles =
    [
        new("explosivo", "Explosivo", "Ritmo rápido, cortes al golpe, colores saturados y mucho impacto.", "energica", 3,
            ["corte", "zoom", "destello", "barrido"], ["escala_rebote", "deslizar_lado", "revelado_mascara"],
            ["zoom_in", "parallax", "paneo_horizontal"], ["rayos", "explosion_comic", "lineas_velocidad", "destellos", "confeti"], ["rebote", "palabra_a_palabra"]),
        new("cinematico", "Cinemático", "Movimientos de cámara lentos, luz y profundidad; tono de tráiler.", "cinematica", 2,
            ["fundido", "circular", "deslizar"], ["enfoque", "revelado_mascara", "aparecer"],
            ["zoom_in", "zoom_out", "parallax", "paneo_vertical"], ["luces_bokeh", "profundidad", "vineta", "brillo_barrido", "particulas"], ["mascara", "palabra_a_palabra"]),
        new("divertido", "Divertido", "Rebotes, colores alegres y elementos juguetones.", "alegre", 3,
            ["deslizar", "circular", "zoom"], ["escala_rebote", "deslizar_arriba", "deslizar_lado"],
            ["zoom_in", "paneo_horizontal", "parallax"], ["confeti", "destellos", "particulas", "explosion_comic", "anillo_pulso"], ["rebote", "maquina"]),
        new("premium", "Premium", "Composición limpia, mucho aire, brillos sutiles y tipografía elegante.", "elegante", 1,
            ["fundido", "deslizar"], ["aparecer", "enfoque", "revelado_mascara"],
            ["zoom_out", "estatica", "parallax"], ["brillo_barrido", "profundidad", "luces_bokeh", "vineta"], ["mascara", "aparecer"]),
    ];

    public static TipoEscena? TipoEscenaPorId(string? id) => TiposEscena.FirstOrDefault(t => t.Id == id);
    public static Transicion? TransicionPorId(string? id) => Transiciones.FirstOrDefault(t => t.Id == id);
    public static PerfilCreativo? PerfilPorId(string? id) => Perfiles.FirstOrDefault(p => p.Id == id);

    /// <summary>Todo el catálogo como objeto serializable (para la interfaz, Remotion y la prueba de contrato).</summary>
    public static object Exportar() => new
    {
        version = Version, fps = Fps, maxEscenas = MaxEscenas, maxEfectosPorEscena = MaxEfectosPorEscena, maxSonidosPorEscena = MaxSonidosPorEscena,
        duracionMinTotal = DuracionMinTotal, duracionMaxTotal = DuracionMaxTotal, maxTextoCta = MaxTextoCta, maxTextoCtaSecundario = MaxTextoCtaSecundario,
        tiposAnuncio = TiposAnuncio, tiposEscena = TiposEscena, entradas = Entradas, salidas = Salidas, camaras = Camaras,
        transiciones = Transiciones, efectos = Efectos, animacionesTexto = AnimacionesTexto, musica = Musica, sonidos = Sonidos,
        canalesCta = CanalesCta, perfiles = Perfiles,
    };
}
