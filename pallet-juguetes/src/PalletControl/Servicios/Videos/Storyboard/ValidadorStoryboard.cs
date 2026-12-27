using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PalletControl.Servicios.Videos.Storyboard;

/// <summary>
/// Validador del storyboard. Se aplica a todo storyboard antes de previsualizarlo o renderizarlo, venga del motor creativo,
/// del editor o de una regeneración de escena. Reglas:
///   · estructura: versión, tipo de anuncio, perfil, escenas (inicio con gancho, llamado a la acción, fin con cierre de marca);
///   · catálogo cerrado: todo identificador (escena, animación, cámara, transición, efecto, música, sonido, canal) debe existir;
///   · datos reales: productos y fotos deben pertenecer a la selección; el precio nunca viene en el storyboard;
///   · textos: longitud máxima, sin marcado ni enlaces, sin precios ni porcentajes, sin números ni afirmaciones comerciales
///     (descuentos, envío, existencias, garantía…) que no estén en los datos del producto;
///   · tiempos: duración por tipo de escena, transiciones que caben en sus escenas y duración total recalculada.
/// Devuelve errores (impiden usarlo), avisos (se corrigió algo menor) y la versión normalizada.
/// </summary>
public static class ValidadorStoryboard
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Regex IdEscena = new("^[a-z0-9_-]{1,24}$", RegexOptions.Compiled);
    private static readonly Regex Numero = new(@"\d+", RegexOptions.Compiled);
    private static readonly Regex Marcado = new(@"[<>{}\[\]`\\|$%@#*_~=]|https?:|www\.|\.com\b|\.mx\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Afirmaciones que el modelo no puede hacer salvo que aparezcan en los datos del producto.</summary>
    private static readonly (string Patron, string Motivo)[] Afirmaciones =
    [
        (@"\bdescuento", "descuentos"), (@"\brebaj", "rebajas"), (@"\bgratis\b", "regalos o gratuidad"), (@"\benvio", "envíos"),
        (@"\b\d\s*x\s*\d\b", "promociones del tipo 2x1"), (@"\bultim[oa]s?\s+(pieza|unidad)", "existencias"), (@"\bexistencia", "existencias"),
        (@"\bstock\b", "existencias"), (@"\bagotad", "existencias"), (@"\bquedan\b", "existencias"), (@"\bgarantia", "garantías"),
        (@"\bliquidacion", "liquidaciones"), (@"\btiempo limitado", "plazos de promoción"), (@"\bsolo hoy\b|\bhoy solo\b", "plazos de promoción"),
        (@"\bprecio especial", "precios especiales"), (@"\bmas vendid", "rankings de ventas"), (@"\bnumero 1\b|\b#1\b", "rankings"),
        (@"\bmejor precio", "comparaciones de precio"), (@"\bmas barat", "comparaciones de precio"),
    ];

    /// <summary>Palabras de promoción permitidas solo si el producto tiene precio de comparación real en la BD.</summary>
    private static readonly string[] SoloConComparacion = [@"\boferta", @"\bpromocion", @"\bahorra"];

    public static ResultadoValidacion Validar(StoryboardAnuncio? entrada, ContextoValidacion ctx)
    {
        var errores = new List<ProblemaStoryboard>();
        var avisos = new List<ProblemaStoryboard>();
        void E(string ruta, string m) => errores.Add(new(ruta, m));
        void A(string ruta, string m) => avisos.Add(new(ruta, m));

        if (entrada is null) { E("", "El storyboard está vacío."); return new(false, errores, avisos, null); }
        var s = JsonSerializer.Deserialize<StoryboardAnuncio>(JsonSerializer.Serialize(entrada, Json), Json)!; // copia de trabajo

        if (s.Version != CatalogoCreativo.Version) E("version", $"Versión de storyboard no admitida ({s.Version}).");
        if (!CatalogoCreativo.TiposAnuncio.Any(t => t.Id == s.TipoAnuncio)) E("tipoAnuncio", "Tipo de anuncio no válido.");
        if (CatalogoCreativo.PerfilPorId(s.Perfil) is null) E("perfil", "Perfil creativo no válido.");
        s.Titulo = Limpiar(s.Titulo);
        if (s.Titulo.Length > 60) E("titulo", "El título de la propuesta no puede pasar de 60 caracteres.");

        // Música
        s.Musica ??= new MusicaStoryboard { Pista = CatalogoCreativo.PerfilPorId(s.Perfil)?.Musica ?? "ninguna" };
        if (!CatalogoCreativo.Musica.Any(m => m.Id == s.Musica.Pista)) E("musica.pista", "Pista de música no válida.");
        if (s.Musica.Volumen is < 0 or > 1) E("musica.volumen", "El volumen debe estar entre 0 y 1.");

        // Escenas
        var escenas = s.Escenas ?? [];
        if (escenas.Count < 2) E("escenas", "El anuncio necesita al menos 2 escenas.");
        if (escenas.Count > CatalogoCreativo.MaxEscenas) E("escenas", $"Máximo {CatalogoCreativo.MaxEscenas} escenas por anuncio.");
        var ids = new HashSet<string>();
        for (var i = 0; i < escenas.Count; i++)
        {
            var e = escenas[i];
            var r = $"escenas[{i}]";
            if (e is null) { E(r, "Escena vacía."); continue; }
            if (string.IsNullOrWhiteSpace(e.Id) || !IdEscena.IsMatch(e.Id)) E(r + ".id", "Id de escena no válido (minúsculas, números, - o _; hasta 24).");
            else if (!ids.Add(e.Id)) E(r + ".id", $"El id «{e.Id}» está repetido.");

            var tipo = CatalogoCreativo.TipoEscenaPorId(e.Tipo);
            if (tipo is null) { E(r + ".tipo", "Tipo de escena no válido."); continue; }
            if (e.DuracionSeg < tipo.DuracionMin || e.DuracionSeg > tipo.DuracionMax)
                E(r + ".duracionSeg", $"«{tipo.Nombre}» debe durar entre {tipo.DuracionMin.ToString(CultureInfo.InvariantCulture)} y {tipo.DuracionMax.ToString(CultureInfo.InvariantCulture)} s.");
            e.DuracionSeg = Math.Round(e.DuracionSeg, 2);

            // Producto y foto reales
            ProductoContexto? prod = null;
            if (!string.IsNullOrWhiteSpace(e.ProductoId))
            {
                if (!ctx.Productos.TryGetValue(e.ProductoId, out prod)) E(r + ".productoId", "El producto no está en la selección del anuncio.");
            }
            else if (tipo.RequiereProducto) E(r + ".productoId", $"«{tipo.Nombre}» necesita un producto.");
            else e.ProductoId = null;

            if (tipo.Id == "cierre_marca" && !string.IsNullOrWhiteSpace(e.FotoId)) { A(r + ".fotoId", "El cierre de marca no usa foto; se quitó."); e.FotoId = null; }
            else if (!string.IsNullOrWhiteSpace(e.FotoId))
            {
                if (prod is null) E(r + ".fotoId", "Una foto solo puede usarse junto con su producto.");
                else if (!prod.FotoIds.Contains(e.FotoId)) E(r + ".fotoId", "La foto no pertenece a ese producto.");
            }
            else if (tipo.RequiereFoto) E(r + ".fotoId", $"«{tipo.Nombre}» necesita una foto original del producto.");
            else e.FotoId = null;

            if (tipo.Id == "precio" && prod is not null && prod.PrecioAnunciado <= 0) E(r + ".productoId", "El producto no tiene precio de venta.");

            // Textos
            e.TextoPrincipal = Limpiar(e.TextoPrincipal);
            e.TextoSecundario = Limpiar(e.TextoSecundario);
            if (tipo.TextoPrincipalObligatorio && e.TextoPrincipal.Length == 0) E(r + ".textoPrincipal", $"«{tipo.Nombre}» necesita texto principal.");
            IReadOnlyList<ProductoContexto> fuentes = prod is not null ? [prod] : ctx.Productos.Values.ToList();
            RevisarTexto(e.TextoPrincipal, tipo.MaxTextoPrincipal, r + ".textoPrincipal", fuentes, E);
            RevisarTexto(e.TextoSecundario, tipo.MaxTextoSecundario, r + ".textoSecundario", fuentes, E);

            // Catálogo cerrado (con valores predeterminados cuando faltan)
            e.AnimacionTexto = Id(e.AnimacionTexto, "aparecer", CatalogoCreativo.AnimacionesTexto, r + ".animacionTexto", "Animación de texto", E);
            e.Entrada = Id(e.Entrada, "aparecer", CatalogoCreativo.Entradas, r + ".entrada", "Animación de entrada", E);
            e.Salida = Id(e.Salida, "ninguna", CatalogoCreativo.Salidas, r + ".salida", "Animación de salida", E);
            e.Camara = Id(e.Camara, "estatica", CatalogoCreativo.Camaras, r + ".camara", "Movimiento de cámara", E);
            if (i == escenas.Count - 1) e.Transicion = "corte";
            else if (string.IsNullOrWhiteSpace(e.Transicion)) e.Transicion = "corte";
            else if (CatalogoCreativo.TransicionPorId(e.Transicion) is null) E(r + ".transicion", "Transición no válida.");
            e.Efectos = Lista(e.Efectos, CatalogoCreativo.Efectos, CatalogoCreativo.MaxEfectosPorEscena, r + ".efectos", "efectos", E);
            e.Sonidos = Lista(e.Sonidos, CatalogoCreativo.Sonidos, CatalogoCreativo.MaxSonidosPorEscena, r + ".sonidos", "sonidos", E);
        }

        // Narrativa: gancho al inicio, llamado a la acción y cierre de marca al final.
        var validas = escenas.Where(e => e is not null).ToList();
        if (validas.Count >= 2)
        {
            if (validas[0].Tipo != "hook") E("escenas[0].tipo", "El anuncio debe empezar con un gancho (hook).");
            if (validas[^1].Tipo != "cierre_marca") E($"escenas[{validas.Count - 1}].tipo", "El anuncio debe terminar con el cierre de marca.");
            if (!validas.Any(e => e.Tipo == "llamado")) E("escenas", "Falta la escena de llamado a la acción.");
            if (validas.Count(e => e.Tipo == "hook") > 1) E("escenas", "Solo puede haber un gancho.");
            if (validas.Count(e => e.Tipo == "cierre_marca") > 1) E("escenas", "Solo puede haber un cierre de marca.");
            if (!validas.Any(e => e.Tipo == "exhibicion")) E("escenas", "Falta al menos una escena de exhibición del producto.");
            if (!validas.Any(e => e.Tipo == "precio")) A("escenas", "El anuncio no muestra ningún precio.");
            var productos = validas.Where(e => e.ProductoId is not null).Select(e => e.ProductoId!).Distinct().ToList();
            if (s.TipoAnuncio == "producto_individual" && productos.Count > 1) E("escenas", "Un anuncio de producto individual solo puede mostrar un juguete.");
            if (s.TipoAnuncio == "carrusel" && productos.Count < 2) E("escenas", "Un carrusel necesita al menos 2 juguetes.");
        }

        // Tiempos: cada transición cabe en la mitad de las escenas que une; duración total recalculada.
        decimal total = 0;
        for (var i = 0; i < validas.Count; i++)
        {
            total += validas[i].DuracionSeg;
            if (i == validas.Count - 1) continue;
            var t = CatalogoCreativo.TransicionPorId(validas[i].Transicion);
            if (t is null) continue;
            if (t.DuracionSeg > Math.Min(validas[i].DuracionSeg, validas[i + 1].DuracionSeg) / 2)
                E($"escenas[{i}].transicion", $"La transición «{t.Nombre}» es demasiado larga para escenas tan cortas.");
            total -= t.DuracionSeg;
        }
        // Sin cortes abruptos: pocos cortes secos y nunca justo antes del cierre de marca.
        var cortes = validas.Take(Math.Max(0, validas.Count - 1)).Count(e => e.Transicion == "corte");
        if (cortes > CatalogoCreativo.MaxCortesSecos)
            E("escenas", $"Hay {cortes} cortes secos; el máximo es {CatalogoCreativo.MaxCortesSecos}. Usa transiciones en los demás cambios de escena.");
        if (validas.Count >= 2 && validas[^1].Tipo == "cierre_marca" && validas[^2].Transicion == "corte")
            E($"escenas[{validas.Count - 2}].transicion", "La entrada al cierre de marca debe ser suave: usa una transición en lugar del corte seco.");
        total = Math.Round(total, 2);
        if (validas.Count >= 2 && (total < CatalogoCreativo.DuracionMinTotal || total > CatalogoCreativo.DuracionMaxTotal))
            E("duracionSeg", $"El anuncio debe durar entre {CatalogoCreativo.DuracionMinTotal} y {CatalogoCreativo.DuracionMaxTotal} s (dura {total.ToString(CultureInfo.InvariantCulture)} s).");
        if (s.DuracionSeg != 0 && Math.Abs(s.DuracionSeg - total) > 0.05m)
            A("duracionSeg", $"La duración declarada ({s.DuracionSeg.ToString(CultureInfo.InvariantCulture)} s) no coincidía con las escenas; se usa {total.ToString(CultureInfo.InvariantCulture)} s.");
        s.DuracionSeg = total;

        // Llamado a la acción
        if (s.Cta is null) E("cta", "Falta el llamado a la acción.");
        else
        {
            s.Cta.Texto = Limpiar(s.Cta.Texto);
            s.Cta.TextoSecundario = Limpiar(s.Cta.TextoSecundario);
            if (s.Cta.Texto.Length == 0) E("cta.texto", "El llamado a la acción necesita texto.");
            var todos = ctx.Productos.Values.ToList();
            RevisarTexto(s.Cta.Texto, CatalogoCreativo.MaxTextoCta, "cta.texto", todos, E);
            RevisarTexto(s.Cta.TextoSecundario, CatalogoCreativo.MaxTextoCtaSecundario, "cta.textoSecundario", todos, E);
            s.Cta.Canal = Id(s.Cta.Canal, "ninguno", CatalogoCreativo.CanalesCta, "cta.canal", "Canal", E);
            if (s.Cta.Canal is "whatsapp" or "telefono" && !ctx.CanalesConfigurados.Contains(s.Cta.Canal))
                E("cta.canal", s.Cta.Canal == "whatsapp" ? "Configura el WhatsApp en la identidad visual para usarlo en el llamado." : "Configura el teléfono en la identidad visual para usarlo en el llamado.");
        }

        s.Escenas = escenas;
        return new(errores.Count == 0, errores, avisos, errores.Count == 0 ? s : null);
    }

    // ---------------- textos ----------------

    private static void RevisarTexto(string texto, int max, string ruta, IReadOnlyList<ProductoContexto> fuentes, Action<string, string> E)
    {
        if (texto.Length == 0) return;
        if (texto.Length > max) E(ruta, $"Máximo {max} caracteres ({texto.Length}).");
        if (Marcado.IsMatch(texto)) { E(ruta, "El texto no puede llevar símbolos de precio o porcentaje, enlaces, usuarios ni marcado."); return; }

        var origen = Normalizar(string.Join(" ", fuentes.Select(p => p.Nombre + " " + p.Descripcion + " " + p.Categoria + " " + p.Marca)));
        var t = Normalizar(texto);
        var numerosOrigen = Numero.Matches(origen).Select(m => m.Value).ToHashSet();
        var inventados = Numero.Matches(t).Select(m => m.Value).Where(n => !numerosOrigen.Contains(n)).Distinct().ToList();
        if (inventados.Count > 0) E(ruta, $"El texto menciona números que no están en los datos del producto ({string.Join(", ", inventados)}).");

        foreach (var (patron, motivo) in Afirmaciones)
            if (Regex.IsMatch(t, patron) && !Regex.IsMatch(origen, patron)) { E(ruta, $"El texto no puede afirmar {motivo} que no estén en los datos del producto."); return; }
        var conComparacion = fuentes.Any(p => p.TienePrecioComparacion);
        foreach (var patron in SoloConComparacion)
            if (Regex.IsMatch(t, patron) && !conComparacion && !Regex.IsMatch(origen, patron))
            { E(ruta, "Solo se puede hablar de oferta o promoción cuando el producto tiene un precio de comparación real."); return; }
    }

    /// <summary>
    /// Reglas de texto sin datos de producto (textos que captura el usuario para la identidad): longitud, sin marcado,
    /// sin números ni afirmaciones comerciales (descuentos, envíos, existencias…). Devuelve los mensajes de error.
    /// </summary>
    public static List<string> RevisarTextoLibre(string texto, int max)
    {
        var errores = new List<string>();
        RevisarTexto(Limpiar(texto), max, "", [], (_, m) => errores.Add(m
            .Replace("menciona números que no están en los datos del producto", "no puede llevar números")
            .Replace(" que no estén en los datos del producto", "")));
        return errores;
    }

    /// <summary>Recorta, quita saltos de línea, caracteres de control y espacios repetidos.</summary>
    public static string Limpiar(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s) sb.Append(char.IsControl(c) ? ' ' : c);
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }

    /// <summary>Minúsculas y sin acentos, para comparar afirmaciones de forma estable.</summary>
    public static string Normalizar(string s)
    {
        var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    // ---------------- catálogo ----------------

    private static string Id(string? valor, string predeterminado, IEnumerable<ElementoCatalogo> catalogo, string ruta, string nombre, Action<string, string> E)
    {
        if (string.IsNullOrWhiteSpace(valor)) return predeterminado;
        if (!catalogo.Any(c => c.Id == valor)) { E(ruta, $"{nombre} no válida: «{Recortar(valor)}»."); return valor; }
        return valor;
    }

    private static List<string> Lista(List<string>? valores, IEnumerable<ElementoCatalogo> catalogo, int max, string ruta, string nombre, Action<string, string> E)
    {
        var lista = (valores ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList();
        if (lista.Count > max) E(ruta, $"Máximo {max} {nombre} por escena.");
        foreach (var v in lista.Where(v => !catalogo.Any(c => c.Id == v))) E(ruta, $"Valor no válido en {nombre}: «{Recortar(v)}».");
        return lista;
    }

    private static string Recortar(string v) => v.Length > 30 ? v[..30] + "…" : v;
}
