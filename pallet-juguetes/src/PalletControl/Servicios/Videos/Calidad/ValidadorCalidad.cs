using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using PalletControl.Servicios.Videos.Identidad;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Servicios.Videos.Calidad;

/// <summary>Una revisión de calidad: ok, aviso (se puede exportar) o error (no se exporta). Resumen = qué se garantiza; Problemas = qué falta.</summary>
public record RevisionCalidad(string Id, string Nombre, string Estado, string Resumen, IReadOnlyList<string> Problemas);

public record ReporteCalidad(bool Apto, IReadOnlyList<RevisionCalidad> Revisiones);

/// <summary>Lo que render.mjs midió en el MP4 (línea «VERIFICACION {json}»).</summary>
public record VerificacionMp4(decimal EsperadoSeg, string? Error, VideoMedido? Video, AudioMedido? Audio, decimal Duracion);
public record VideoMedido(string? Codec, int Ancho, int Alto, decimal Fps, string? Pixeles, string? Color, decimal Inicio, decimal Duracion);
public record AudioMedido(string? Codec, int Muestreo, int Canales, decimal Inicio, decimal Duracion);

/// <summary>
/// Fase 7 · Calidad y validaciones. Antes de exportar un anuncio revisa con los datos reales lo que el storyboard no
/// puede saber: fotografías originales legibles y con resolución suficiente, identidad visual válida, transiciones sin
/// cortes abruptos, audio y cierre con llamado e identidad. Después de renderizar (cualquier video, también el
/// carrusel) comprueba el archivo: 1080×1920, 30 FPS, H.264 yuv420p, AAC y audio sincronizado con el video.
/// La legibilidad del tamaño de los textos se mide en Remotion con el mismo cálculo que los dibuja (anuncio/calidad.ts).
/// </summary>
public static class ValidadorCalidad
{
    public const string Ok = "ok", Aviso = "aviso", Falla = "error";

    /// <summary>Lado mayor mínimo recomendado (px): por debajo, la foto se amplía y pierde nitidez.</summary>
    public const int LadoRecomendado = 800;
    /// <summary>Por debajo de este lado mayor la foto se muestra más pequeña (Remotion limita la ampliación a 2.5×).</summary>
    public const int LadoMinimo = 400;
    /// <summary>Proporción máxima (lado mayor / menor) que se ve bien en un encuadre vertical.</summary>
    public const double ProporcionMaxima = 3.0;
    /// <summary>Diferencia máxima tolerada entre audio y video, y entre la duración esperada y la real (s).</summary>
    public const decimal ToleranciaSeg = 0.1m;

    public static ReporteCalidad Revisar(StoryboardAnuncio sb, IReadOnlyDictionary<string, ProductoVideo> productos,
        ConfiguracionVideo cfg, Func<string, string?> rutaFoto, string? rutaLogo, string? rutaMusica)
    {
        var escenas = sb.Escenas ?? [];
        var r = new List<RevisionCalidad>
        {
            Fotos(escenas, productos, rutaFoto),
            Identidad(cfg, rutaLogo),
            Legibilidad(cfg),
            Transiciones(sb, escenas),
            Audio(sb, cfg, rutaMusica),
            Cierre(escenas, cfg, rutaLogo),
            Formato(),
        };
        return new ReporteCalidad(r.All(x => x.Estado != Falla), r);
    }

    // 1-2. Fotografías originales, proporciones y resolución.
    private static RevisionCalidad Fotos(List<EscenaStoryboard> escenas, IReadOnlyDictionary<string, ProductoVideo> productos, Func<string, string?> rutaFoto)
    {
        var d = new List<string>();
        var estado = Ok;
        var revisadas = new HashSet<string>();
        foreach (var e in escenas.Where(e => e.FotoId is not null && e.ProductoId is not null))
        {
            if (!revisadas.Add(e.FotoId!)) continue;
            if (!productos.TryGetValue(e.ProductoId!, out var p)) { estado = Falla; d.Add("Un juguete del anuncio ya no está disponible."); continue; }
            var fotos = (p.FotoPrincipal is null ? [] : new[] { p.FotoPrincipal }).Concat(p.FotosAdicionales).ToList();
            var foto = fotos.FirstOrDefault(f => f.Id == e.FotoId);
            var n = foto is null ? 0 : fotos.IndexOf(foto) + 1;
            var ruta = foto is null ? null : rutaFoto(foto.Archivo);
            var dim = ruta is null ? null : InspectorImagen.Leer(ruta);
            if (dim is null) { estado = Falla; d.Add($"«{p.Nombre}»: la foto elegida ya no existe o no es una imagen válida."); continue; }
            var mayor = Math.Max(dim.Ancho, dim.Alto);
            var proporcion = (double)mayor / Math.Min(dim.Ancho, dim.Alto);
            if (mayor < LadoMinimo)
            {
                if (estado == Ok) estado = Aviso;
                d.Add($"«{p.Nombre}», foto {n}: mide {dim.Ancho}×{dim.Alto} px. Se mostrará más pequeña para no pixelarse; conviene una foto de al menos {LadoRecomendado} px.");
            }
            else if (mayor < LadoRecomendado)
            {
                if (estado == Ok) estado = Aviso;
                d.Add($"«{p.Nombre}», foto {n}: mide {dim.Ancho}×{dim.Alto} px y puede verse poco nítida; conviene al menos {LadoRecomendado} px en su lado mayor.");
            }
            if (proporcion > ProporcionMaxima)
            {
                if (estado == Ok) estado = Aviso;
                d.Add($"«{p.Nombre}», foto {n}: es muy alargada ({dim.Ancho}×{dim.Alto}); se verá completa pero pequeña.");
            }
        }
        var resumen = revisadas.Count == 0
            ? "El anuncio no usa fotografías."
            : $"{revisadas.Count} fotografía(s) original(es) de los juguetes, sin recortes, sin filtros de color y con su proporción real.";
        return new("fotos", "Fotografías originales", revisadas.Count == 0 ? Falla : estado, resumen, d);
    }

    // 7. Identidad visual consistente.
    private static RevisionCalidad Identidad(ConfiguracionVideo cfg, string? rutaLogo)
    {
        var v = ValidadorIdentidad.Validar(cfg.Identidad);
        var d = new List<string>();
        var estado = Ok;
        if (!v.Valido) { estado = Falla; d.AddRange(v.Errores.Select(x => x.Mensaje)); }
        var id = v.Normalizada ?? new IdentidadVisual();
        if (!string.IsNullOrWhiteSpace(cfg.Logo) && (rutaLogo is null || InspectorImagen.Leer(rutaLogo) is null))
        {
            if (estado == Ok) estado = Aviso;
            d.Add("El logotipo configurado ya no existe o no es una imagen válida: el anuncio saldrá sin logo.");
        }
        var resumen = $"Los mismos colores, tipografía ({CatalogoCreativo.Tipografias.FirstOrDefault(x => x.Id == id.Tipografia)?.Nombre ?? id.Tipografia}) y cierre ({CatalogoCreativo.EstilosCierre.FirstOrDefault(x => x.Id == id.EstiloCierre)?.Nombre ?? id.EstiloCierre}) en todas las escenas.";
        return new("identidad", "Identidad visual", estado, resumen, d);
    }

    // 4. Textos legibles: contraste de la identidad (el tamaño de cada texto se mide en Remotion).
    private static RevisionCalidad Legibilidad(ConfiguracionVideo cfg)
    {
        var v = ValidadorIdentidad.Validar(cfg.Identidad);
        var contraste = v.Errores.Concat(v.Avisos).Where(x => x.Campo.StartsWith("colores", StringComparison.Ordinal)).ToList();
        var resumen = $"Contraste del texto sobre el fondo de al menos {ValidadorIdentidad.ContrasteMinimoTexto.ToString(CultureInfo.InvariantCulture)}:1 (WCAG AA). " +
            "El tamaño de cada texto se mide con el mismo cálculo con el que se dibuja; un texto ilegible detiene la exportación.";
        var d = contraste.Select(x => x.Mensaje).ToList();
        var estado = v.Errores.Any(x => x.Campo.StartsWith("colores", StringComparison.Ordinal)) ? Falla : contraste.Count > 0 ? Aviso : Ok;
        return new("legibilidad", "Textos legibles", estado, resumen, d);
    }

    // 6. Sin cortes abruptos.
    private static RevisionCalidad Transiciones(StoryboardAnuncio sb, List<EscenaStoryboard> escenas)
    {
        var d = new List<string>();
        var estado = Ok;
        // La transición de la última escena no se usa (no hay escena siguiente).
        var cambios = escenas.Take(Math.Max(0, escenas.Count - 1)).Select((e, i) => (e, i)).ToList();
        var cortes = cambios.Where(x => x.e.Transicion == "corte").ToList();
        // El validador del storyboard ya impide más cortes del máximo y el corte hacia el cierre; aquí se reafirma por si acaso.
        if (cortes.Count > CatalogoCreativo.MaxCortesSecos)
        {
            estado = Falla;
            d.Add($"Hay {cortes.Count} cortes secos; el máximo es {CatalogoCreativo.MaxCortesSecos}. Cambia algunos por fundido, deslizar o destello.");
        }
        if (sb.Perfil is "cinematico" or "premium" && cortes.Count > 0)
        {
            if (estado == Ok) estado = Aviso;
            d.Add($"El perfil {CatalogoCreativo.PerfilPorId(sb.Perfil)?.Nombre.ToLowerInvariant() ?? sb.Perfil} se ve mejor sin cortes secos (escena {string.Join(", ", cortes.Select(x => x.i + 1))}).");
        }
        var hacia = cambios.Where(x => x.e.Transicion == "corte" && x.i + 1 < escenas.Count && escenas[x.i + 1].Tipo == "cierre_marca").ToList();
        if (hacia.Count > 0)
        {
            if (estado == Ok) estado = Aviso;
            d.Add("La entrada al cierre de marca se ve mejor con una transición suave que con un corte seco.");
        }
        var resumen = $"{cambios.Count - cortes.Count} de {cambios.Count} cambios de escena con transición; la música entra y sale con desvanecido y el cierre se apaga suavemente.";
        return new("transiciones", "Sin cortes abruptos", estado, resumen, d);
    }

    // 5. Sincronización audiovisual.
    private static RevisionCalidad Audio(StoryboardAnuncio sb, ConfiguracionVideo cfg, string? rutaMusica)
    {
        var d = new List<string>();
        var estado = Ok;
        var pista = sb.Musica?.Pista ?? "ninguna";
        var conMusica = cfg.Musica && pista != "ninguna";
        if (!conMusica && !cfg.Efectos) { estado = Aviso; d.Add("El anuncio no lleva música ni efectos: se exporta con audio en silencio."); }
        if (conMusica && (sb.Musica?.Volumen ?? 0) <= 0) { estado = Aviso; d.Add("La música tiene volumen 0."); }
        if (conMusica && pista == "propia" && rutaMusica is null) { estado = Aviso; d.Add("La música propia ya no está disponible: se usa la pista del perfil."); }
        var resumen = "Música y efectos se colocan por cuadro (30 por segundo) en el inicio de cada escena; al exportar se comprueba que audio y video duren lo mismo.";
        if (conMusica && pista != "propia" && Anuncio.RitmoMusical.Alinear(sb) is { Bpm: { } bpm } ritmo)
            resumen += $" Los cambios de escena caen en el pulso de la música ({bpm} BPM): {ritmo.Alineados} de {ritmo.Puntos}.";
        else if (conMusica && pista == "propia")
            resumen += " Con música propia no se conoce el tempo, así que los cambios de escena no se ajustan al pulso.";
        return new("audio", "Sincronización audiovisual", estado, resumen, d);
    }

    // 8. Final con llamado a la acción e identidad.
    private static RevisionCalidad Cierre(List<EscenaStoryboard> escenas, ConfiguracionVideo cfg, string? rutaLogo)
    {
        var d = new List<string>();
        var estado = Ok;
        if (escenas.Count == 0 || escenas[^1].Tipo != "cierre_marca") { estado = Falla; d.Add("El anuncio debe terminar con el cierre de marca."); }
        else if (escenas.Count < 2 || escenas[^2].Tipo != "llamado") { estado = Aviso; d.Add("Conviene que el llamado a la acción vaya justo antes del cierre."); }
        var contactos = new[] { cfg.WhatsApp, cfg.Telefono, cfg.Facebook, cfg.Instagram, cfg.TikTok }.Count(x => !string.IsNullOrWhiteSpace(x));
        if (string.IsNullOrWhiteSpace(cfg.NombreComercial) && rutaLogo is null && contactos == 0)
        {
            if (estado == Ok) estado = Aviso;
            d.Add("La identidad no tiene nombre comercial, logotipo ni contactos: el cierre solo mostrará el llamado.");
        }
        var resumen = "Termina con el llamado a la acción y el cierre con la identidad configurada" + (contactos > 0 ? $" ({contactos} contacto(s))." : ".");
        return new("cierre", "Cierre con llamado e identidad", estado, resumen, d);
    }

    private static RevisionCalidad Formato() => new("formato", "Formato de exportación", Ok,
        $"MP4 vertical {FormatosVideo.Ancho} × {FormatosVideo.Alto}, {FormatosVideo.Fps} FPS, H.264 (yuv420p, BT.709) y audio AAC. Se comprueba en el archivo terminado.", []);

    // ---------------- Después de renderizar ----------------

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = JsonNumberHandling.AllowReadingFromString };

    public static VerificacionMp4? LeerVerificacion(string json)
    {
        try { return JsonSerializer.Deserialize<VerificacionMp4>(json, Json); }
        catch (JsonException) { return null; }
    }

    /// <summary>Compara el MP4 real con la especificación. escala = 0.5 en la vista previa en video (540×960).</summary>
    public static RevisionCalidad VerificarArchivo(VerificacionMp4? m, decimal escala = 1)
    {
        if (m is null || m.Error is not null || m.Video is null)
            return new("archivo", "Archivo verificado", Aviso, "El video se generó, pero no se pudo medir el archivo terminado.", m?.Error is { } e ? [e] : []);
        var d = new List<string>();
        var v = m.Video;
        int ancho = (int)Math.Round(FormatosVideo.Ancho * escala), alto = (int)Math.Round(FormatosVideo.Alto * escala);
        void Falta(string x) => d.Add(x);
        if (v.Ancho != ancho || v.Alto != alto) Falta($"Resolución {v.Ancho}×{v.Alto} (se esperaba {ancho}×{alto}).");
        if (Math.Abs(v.Fps - FormatosVideo.Fps) > 0.01m) Falta($"{v.Fps.ToString("0.##", CultureInfo.InvariantCulture)} FPS (se esperaban {FormatosVideo.Fps}).");
        if (v.Codec != "h264") Falta($"Códec de video {v.Codec} (se esperaba H.264).");
        if (v.Pixeles != "yuv420p") Falta($"Formato de color {v.Pixeles} (se esperaba yuv420p).");
        if (v.Color is not null && v.Color != "bt709") Falta($"Espacio de color {v.Color} (se esperaba BT.709).");
        if (Math.Abs(v.Duracion - m.EsperadoSeg) > ToleranciaSeg + 1m / FormatosVideo.Fps)
            Falta($"Dura {v.Duracion.ToString("0.00", CultureInfo.InvariantCulture)} s (se esperaban {m.EsperadoSeg.ToString("0.00", CultureInfo.InvariantCulture)} s).");
        if (m.Audio is null) Falta("El archivo no tiene pista de audio.");
        else
        {
            if (m.Audio.Codec != "aac") Falta($"Códec de audio {m.Audio.Codec} (se esperaba AAC).");
            if (Math.Abs(m.Audio.Inicio - v.Inicio) > ToleranciaSeg) Falta("El audio no empieza junto con el video.");
            if (Math.Abs(m.Audio.Duracion - v.Duracion) > ToleranciaSeg)
                Falta($"Audio y video no duran lo mismo ({m.Audio.Duracion.ToString("0.00", CultureInfo.InvariantCulture)} s y {v.Duracion.ToString("0.00", CultureInfo.InvariantCulture)} s).");
        }
        var esperado = $"Se esperaba {ancho}×{alto}, {FormatosVideo.Fps} FPS, H.264 yuv420p y audio AAC sincronizado.";
        if (d.Count > 0) return new("archivo", "Archivo verificado", Falla, esperado, d);
        return new("archivo", "Archivo verificado", Ok,
            $"{v.Ancho}×{v.Alto}, {v.Fps.ToString("0.##", CultureInfo.InvariantCulture)} FPS, H.264 {v.Pixeles}{(v.Color is null ? "" : ", " + v.Color.ToUpperInvariant())}, " +
            $"audio AAC {(m.Audio!.Muestreo / 1000m).ToString("0.#", CultureInfo.InvariantCulture)} kHz. " +
            $"Duración {v.Duracion.ToString("0.00", CultureInfo.InvariantCulture)} s; audio y video sincronizados (diferencia {Math.Abs(m.Audio.Duracion - v.Duracion).ToString("0.000", CultureInfo.InvariantCulture)} s).", []);
    }
}
