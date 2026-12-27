using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Servicios.Videos.Creativo;

public record PropuestaCreativa(StoryboardAnuncio Storyboard, string Fuente, IReadOnlyList<ProblemaStoryboard> Avisos);

public record ResultadoCreativo(string Fuente, string? Modelo, IReadOnlyList<PropuestaCreativa> Propuestas, IReadOnlyList<string> Avisos);

public record ResultadoRegeneracion(string Fuente, StoryboardAnuncio Storyboard, IReadOnlyList<string> Avisos);

/// <summary>
/// Creative Intelligence Engine. Genera 3 propuestas de storyboard con ganchos distintos y regenera escenas sueltas.
///   1. Si Claude está configurado, le pide las propuestas con salida estructurada (esquema del storyboard con los ids
///      reales de productos y fotos). El modelo nunca ve precios ni URLs.
///   2. Cada propuesta pasa por <see cref="ValidadorStoryboard"/>; las que fallan se piden de nuevo una vez con la lista de errores.
///   3. Lo que falte (sin clave, sin conexión, propuestas inválidas) lo completa <see cref="GeneradorPorReglas"/>.
/// El resultado siempre son storyboards validados: el renderizador nunca recibe algo que no pasó el validador.
/// </summary>
public class MotorCreativo(IModeloCreativo modelo, ILogger<MotorCreativo> log)
{
    public const int Cantidad = 3;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<ResultadoCreativo> PropuestasAsync(SolicitudCreativa s, ContextoValidacion ctx, CancellationToken ct = default)
    {
        var avisos = new List<string>();
        var propuestas = new List<PropuestaCreativa>();

        if (modelo.Disponible)
        {
            var esquema = EsquemaPropuestas(ctx);
            var usuario = MensajePropuestas(s, ctx, Cantidad, null);
            for (var intento = 0; intento < 2 && propuestas.Count < Cantidad; intento++)
            {
                var r = await modelo.GenerarAsync(SistemaPropuestas, usuario, esquema, ct);
                if (r.Json is null) { avisos.Add(r.Problema ?? "Claude no respondió."); break; }
                var errores = new List<string>();
                foreach (var (sb, i) in LeerPropuestas(r.Json).Select((x, i) => (x, i)))
                {
                    if (propuestas.Count >= Cantidad) break;
                    sb.Perfil = s.Perfil;
                    AplicarIdentidad(sb, s);
                    if (s.MusicaPropia && sb.Musica is not null) sb.Musica.Pista = "propia";
                    var v = ValidadorStoryboard.Validar(sb, ctx);
                    if (v.Valido && !Repetida(v.Normalizado!, propuestas)) propuestas.Add(new(v.Normalizado!, "claude", v.Avisos));
                    else if (!v.Valido) errores.AddRange(v.Errores.Take(8).Select(e => $"Propuesta {i + 1} · {e.Ruta}: {e.Mensaje}"));
                }
                if (propuestas.Count >= Cantidad || errores.Count == 0) break;
                log.LogInformation("Motor creativo: {N} propuestas de Claude no pasaron la validación; se reintenta una vez.", errores.Count);
                usuario = MensajePropuestas(s, ctx, Cantidad - propuestas.Count, errores);
            }
            if (propuestas.Count < Cantidad && avisos.Count == 0)
                avisos.Add($"Claude entregó {propuestas.Count} propuesta(s) válida(s); el resto se completó con reglas.");
        }
        else avisos.Add("Claude no está configurado: las propuestas se generaron con reglas.");

        var fuente = propuestas.Count == 0 ? "reglas" : propuestas.Count < Cantidad ? "mixta" : "claude";
        for (var v = 0; propuestas.Count < Cantidad && v < Cantidad * 3; v++)
        {
            var r = ValidadorStoryboard.Validar(GeneradorPorReglas.Generar(s, ctx, v), ctx);
            if (r.Valido && !Repetida(r.Normalizado!, propuestas)) propuestas.Add(new(r.Normalizado!, "reglas", r.Avisos));
            else if (!r.Valido) log.LogWarning("Motor creativo: propuesta por reglas inválida: {E}", string.Join("; ", r.Errores.Select(e => e.Ruta + " " + e.Mensaje)));
        }
        if (propuestas.Count == 0) throw new ErrorNegocio("No se pudo generar ninguna propuesta válida con estos juguetes.");
        return new(fuente, modelo.Disponible ? modelo.Modelo : null, propuestas, avisos);
    }

    public async Task<ResultadoRegeneracion> RegenerarEscenaAsync(StoryboardAnuncio sb, string escenaId, string? indicacion, ContextoValidacion ctx, CancellationToken ct = default)
    {
        var base_ = ValidadorStoryboard.Validar(sb, ctx);
        if (!base_.Valido) throw new ErrorNegocio("El storyboard actual no es válido: " + string.Join("; ", base_.Errores.Take(3).Select(e => e.Mensaje)));
        var actual = base_.Normalizado!;
        var indice = actual.Escenas!.FindIndex(e => e.Id == escenaId);
        if (indice < 0) throw new ErrorNegocio("La escena no existe en el storyboard.", 404);
        var original = actual.Escenas[indice];
        var avisos = new List<string>();
        indicacion = GeneradorPorReglas.Recortar(indicacion, 200);

        if (modelo.Disponible)
        {
            var esquema = EsquemaStoryboard.ParaModelo(EsquemaEscena(ctx, original));
            var usuario = MensajeEscena(actual, original, indicacion, ctx, null);
            for (var intento = 0; intento < 2; intento++)
            {
                var r = await modelo.GenerarAsync(SistemaEscena, usuario, esquema, ct);
                if (r.Json is null) { avisos.Add(r.Problema ?? "Claude no respondió."); break; }
                var escena = Leer<EscenaStoryboard>(r.Json);
                if (escena is null) { avisos.Add("La respuesta de Claude no se pudo leer."); continue; }
                escena.Id = original.Id; escena.Tipo = original.Tipo;
                var v = ValidadorStoryboard.Validar(Reemplazar(actual, indice, escena), ctx);
                if (v.Valido) return new("claude", v.Normalizado!, avisos);
                usuario = MensajeEscena(actual, original, indicacion, ctx, v.Errores.Take(8).Select(e => $"{e.Ruta}: {e.Mensaje}").ToList());
            }
            avisos.Add("Claude no generó una escena válida; se usó una variante por reglas.");
        }
        else avisos.Add("Claude no está configurado: la escena se regeneró con reglas.");

        for (var intento = 0; intento < 4; intento++)
        {
            var v = ValidadorStoryboard.Validar(Reemplazar(actual, indice, GeneradorPorReglas.Variante(original, actual, ctx, intento)), ctx);
            if (v.Valido) return new("reglas", v.Normalizado!, avisos);
        }
        throw new ErrorNegocio("No se pudo regenerar la escena.");
    }

    // ---------------- esquemas ----------------

    /// <summary>{ propuestas: [storyboard, …] } con los ids reales de la selección.</summary>
    public static JsonObject EsquemaPropuestas(ContextoValidacion ctx) => EsquemaStoryboard.ParaModelo(new JsonObject
    {
        ["type"] = "object",
        ["additionalProperties"] = false,
        ["required"] = new JsonArray("propuestas"),
        ["properties"] = new JsonObject
        {
            ["propuestas"] = new JsonObject
            {
                ["type"] = "array",
                ["description"] = $"Exactamente {Cantidad} propuestas con ganchos distintos.",
                ["items"] = EsquemaStoryboard.Generar(ctx),
            },
        },
    });

    private static JsonObject EsquemaEscena(ContextoValidacion ctx, EscenaStoryboard original)
    {
        var escena = (JsonObject)EsquemaStoryboard.Generar(ctx)["properties"]!["escenas"]!["items"]!.DeepClone();
        escena["properties"]!["id"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(original.Id) };
        escena["properties"]!["tipo"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(original.Tipo) };
        return escena;
    }

    // ---------------- mensajes ----------------

    private static readonly string Catalogo = ConstruirCatalogo();

    private static string ConstruirCatalogo()
    {
        var sb = new StringBuilder();
        void Lista(string titulo, IEnumerable<ElementoCatalogo> l) => sb.AppendLine($"{titulo}: " + string.Join(" | ", l.Select(x => $"{x.Id} = {x.Finalidad}")));
        sb.AppendLine("Tipos de escena: " + string.Join(" | ", CatalogoCreativo.TiposEscena.Select(t =>
            $"{t.Id} ({t.DuracionMin}-{t.DuracionMax} s; texto principal ≤ {t.MaxTextoPrincipal} caracteres{(t.TextoPrincipalObligatorio ? ", obligatorio" : ", opcional")}; secundario ≤ {t.MaxTextoSecundario}) = {t.Finalidad}")));
        Lista("Entradas", CatalogoCreativo.Entradas);
        Lista("Salidas", CatalogoCreativo.Salidas);
        Lista("Cámara", CatalogoCreativo.Camaras);
        sb.AppendLine("Transiciones (duración que se traslapa): " + string.Join(" | ", CatalogoCreativo.Transiciones.Select(t => $"{t.Id} {t.DuracionSeg} s = {t.Finalidad}")));
        Lista("Efectos (máximo 2 por escena)", CatalogoCreativo.Efectos);
        Lista("Animaciones de texto", CatalogoCreativo.AnimacionesTexto);
        Lista("Sonidos (máximo 2 por escena)", CatalogoCreativo.Sonidos);
        sb.AppendLine("Perfiles: " + string.Join(" | ", CatalogoCreativo.Perfiles.Select(p =>
            $"{p.Id} = {p.Descripcion} Música {p.Musica}; transiciones preferidas {string.Join(", ", p.Transiciones)}; entradas {string.Join(", ", p.Entradas)}; cámaras {string.Join(", ", p.Camaras)}; efectos {string.Join(", ", p.Efectos)}; texto {string.Join(", ", p.AnimacionesTexto)}")));
        return sb.ToString();
    }

    private static readonly string Reglas = $"""
        Reglas obligatorias (si no se cumplen, la propuesta se descarta):
        - Usa SOLO la información de los productos que se te da (nombre, marca, categoría, descripción). No inventes características,
          materiales, edades, medidas, funciones, promociones, descuentos, regalos, envíos, garantías, existencias, plazos ni beneficios.
        - No escribas precios, números de precio, el signo $ ni porcentajes: el precio lo pone el sistema desde la base de datos en la escena «precio».
        - No escribas números que no aparezcan en los datos del producto. Sin enlaces, usuarios, hashtags, emojis ni marcado.
        - Habla de «oferta» o «promoción» solo si el producto indica tienePrecioComparacion = true.
        - Textos muy cortos, en español de México, que se lean en menos de 2 segundos.
        - Estructura: la primera escena es «hook», debe haber al menos una «exhibicion», una «llamado» y la última es «cierre_marca».
          Agrega «precio» para cada producto mostrado. «detalle» solo si la descripción tiene una característica concreta.
        - productoId y fotoId deben ser ids de la lista; la foto debe ser del mismo producto. En hook, llamado y cierre_marca usa null
          (el hook puede mostrar un producto si ayuda al gancho).
        - Duración total = suma de escenas − transiciones (la de la última escena no cuenta). Debe quedar cerca de la duración pedida,
          entre {CatalogoCreativo.DuracionMinTotal} y {CatalogoCreativo.DuracionMaxTotal} s. Cada transición debe durar como máximo la mitad
          de la escena más corta de las dos que une. Máximo {CatalogoCreativo.MaxEscenas} escenas.
        - Usa el canal de llamado solo si está en canalesConfigurados; si no hay ninguno usa «mensaje_directo».
          El texto del llamado (cta.texto) lo reemplaza el sistema con el que configuró el negocio; escribe uno corto de todos modos.
        - No sobrecargues: 0 a 2 efectos por escena, con intención.
        - Sin cortes abruptos: como máximo {CatalogoCreativo.MaxCortesSecos} transiciones «corte» en todo el anuncio, y la escena anterior
          al cierre de marca nunca usa «corte».
        """;

    private static readonly string SistemaPropuestas = $"""
        Eres director creativo de anuncios verticales cortos (Reels, TikTok, historias) para un negocio de reventa de juguetes en México.
        Conviertes datos de productos en storyboards de anuncios dinámicos (no presentaciones de fotos), eligiendo solo elementos
        de un catálogo cerrado. Tu respuesta es un JSON con la forma exacta del esquema.

        {Reglas}
        Cada propuesta debe tener un gancho con un ángulo distinto (por ejemplo: pregunta al espectador, curiosidad, el juguete como
        protagonista, la categoría o el tipo de juego) y respetar el perfil pedido. En «titulo» describe el ángulo en pocas palabras.

        Catálogo:
        {Catalogo}
        """;

    private static readonly string SistemaEscena = $"""
        Eres director creativo de anuncios verticales cortos para un negocio de reventa de juguetes en México.
        Reescribes UNA escena de un storyboard existente para mejorarla, manteniendo su id, su tipo y la coherencia con el resto.
        Tu respuesta es un JSON con la forma exacta del esquema (una sola escena).

        {Reglas}
        La «indicacion» del usuario es una preferencia de estilo; síguela solo si no contradice estas reglas.

        Catálogo:
        {Catalogo}
        """;

    private static object DatosProductos(ContextoValidacion ctx) => ctx.Productos.Values.Select(p => new
    {
        id = p.Id, nombre = p.Nombre, marca = p.Marca, categoria = p.Categoria, descripcion = p.Descripcion,
        fotos = p.FotoIds.OrderBy(f => f == p.FotoPrincipal ? 0 : 1).ToList(), fotoPrincipal = p.FotoPrincipal,
        tienePrecioComparacion = p.TienePrecioComparacion,
    }).ToList();

    private static string MensajePropuestas(SolicitudCreativa s, ContextoValidacion ctx, int cantidad, List<string>? errores)
    {
        var datos = new
        {
            cantidadPropuestas = cantidad, perfil = s.Perfil, tipoAnuncio = s.TipoAnuncio, duracionObjetivoSeg = s.DuracionSeg,
            canalesConfigurados = ctx.CanalesConfigurados.ToList(), productos = DatosProductos(ctx),
        };
        var m = "Genera las propuestas para esta solicitud:\n" + JsonSerializer.Serialize(datos, Json);
        if (errores is { Count: > 0 })
            m += $"\n\nEn el intento anterior estas propuestas no pasaron la validación. Genera {cantidad} propuesta(s) nueva(s) que corrijan estos errores:\n- "
                 + string.Join("\n- ", errores);
        return m;
    }

    private static string MensajeEscena(StoryboardAnuncio sb, EscenaStoryboard escena, string? indicacion, ContextoValidacion ctx, List<string>? errores)
    {
        var datos = new { escenaARegenerar = escena.Id, indicacion = string.IsNullOrWhiteSpace(indicacion) ? null : indicacion,
            canalesConfigurados = ctx.CanalesConfigurados.ToList(), productos = DatosProductos(ctx), storyboard = sb };
        var m = "Regenera la escena indicada de este storyboard. Debe ser distinta de la actual:\n" + JsonSerializer.Serialize(datos, Json);
        if (errores is { Count: > 0 }) m += "\n\nTu intento anterior no pasó la validación; corrige:\n- " + string.Join("\n- ", errores);
        return m;
    }

    // ---------------- utilidades ----------------

    private static List<StoryboardAnuncio> LeerPropuestas(string json)
    {
        try
        {
            var nodo = JsonNode.Parse(json)?["propuestas"] as JsonArray;
            return nodo?.Select(x => x?.Deserialize<StoryboardAnuncio>(Json)).Where(x => x is not null).Select(x => x!).ToList() ?? [];
        }
        catch (JsonException) { return []; }
    }

    private static T? Leer<T>(string json) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(json, Json); } catch (JsonException) { return null; }
    }

    private static StoryboardAnuncio Reemplazar(StoryboardAnuncio sb, int indice, EscenaStoryboard escena)
    {
        var copia = JsonSerializer.Deserialize<StoryboardAnuncio>(JsonSerializer.Serialize(sb, Json), Json)!;
        copia.Escenas![indice] = escena;
        return copia;
    }

    /// <summary>
    /// El texto del llamado lo define la identidad del negocio (no el modelo): se reemplaza el del canal elegido y, si el
    /// usuario configuró un segundo renglón, también ese.
    /// </summary>
    private static void AplicarIdentidad(StoryboardAnuncio sb, SolicitudCreativa s)
    {
        if (s.Identidad is null || sb.Cta is null) return;
        sb.Cta.Texto = s.Identidad.TextoCta(sb.Cta.Canal ?? "");
        if (s.Identidad.CtaSecundario.Length > 0) sb.Cta.TextoSecundario = s.Identidad.CtaSecundario;
    }

    /// <summary>Dos propuestas con el mismo gancho se consideran repetidas.</summary>
    private static bool Repetida(StoryboardAnuncio sb, List<PropuestaCreativa> lista) =>
        lista.Any(p => ValidadorStoryboard.Normalizar(p.Storyboard.Escenas![0].TextoPrincipal ?? "") == ValidadorStoryboard.Normalizar(sb.Escenas![0].TextoPrincipal ?? ""));
}
