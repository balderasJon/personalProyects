using System.Text.Json.Nodes;

namespace PalletControl.Servicios.Videos.Storyboard;

/// <summary>
/// Esquema JSON (draft 2020-12) del storyboard, generado a partir del catálogo. Lo usa el motor creativo como formato de
/// salida obligatorio del modelo (herramienta con input_schema) y sirve de documentación del contrato.
/// Con un contexto, los ids de productos y fotos se restringen a los reales de la selección.
/// El esquema limita la forma; las reglas de negocio (narrativa, textos sin afirmaciones inventadas, tiempos) las aplica
/// siempre <see cref="ValidadorStoryboard"/>.
/// </summary>
public static class EsquemaStoryboard
{
    public static JsonObject Generar(ContextoValidacion? ctx = null)
    {
        static JsonArray Enum(IEnumerable<string> v) => new(v.Select(x => (JsonNode)JsonValue.Create(x)!).ToArray());
        static JsonObject Cadena(int max, IEnumerable<string>? valores = null, string? descripcion = null)
        {
            var o = new JsonObject { ["type"] = "string" };
            if (valores is not null) o["enum"] = Enum(valores); else o["maxLength"] = max;
            if (descripcion is not null) o["description"] = descripcion;
            return o;
        }
        static JsonObject Numero(decimal min, decimal max, string? descripcion = null)
        {
            var o = new JsonObject { ["type"] = "number", ["minimum"] = min, ["maximum"] = max };
            if (descripcion is not null) o["description"] = descripcion;
            return o;
        }
        static JsonObject ListaIds(IEnumerable<string> valores, int max) => new()
        {
            ["type"] = "array", ["maxItems"] = max, ["uniqueItems"] = true, ["items"] = new JsonObject { ["type"] = "string", ["enum"] = Enum(valores) },
        };

        var productos = ctx?.Productos.Keys.ToList();
        var fotos = ctx?.Productos.Values.SelectMany(p => p.FotoIds).Distinct().ToList();
        var maxPrincipal = CatalogoCreativo.TiposEscena.Max(t => t.MaxTextoPrincipal);
        var maxSecundario = CatalogoCreativo.TiposEscena.Max(t => t.MaxTextoSecundario);

        var escena = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Enum(["id", "tipo", "duracionSeg", "textoPrincipal", "entrada", "salida", "camara", "transicion", "animacionTexto", "efectos", "sonidos"]),
            ["properties"] = new JsonObject
            {
                ["id"] = new JsonObject { ["type"] = "string", ["pattern"] = "^[a-z0-9_-]{1,24}$" },
                ["tipo"] = Cadena(0, CatalogoCreativo.TiposEscena.Select(t => t.Id),
                    string.Join(" ", CatalogoCreativo.TiposEscena.Select(t => $"{t.Id}: {t.Finalidad} ({t.DuracionMin}-{t.DuracionMax} s, texto principal ≤ {t.MaxTextoPrincipal}, secundario ≤ {t.MaxTextoSecundario})."))),
                ["duracionSeg"] = Numero(CatalogoCreativo.TiposEscena.Min(t => t.DuracionMin), CatalogoCreativo.TiposEscena.Max(t => t.DuracionMax)),
                ["productoId"] = productos is null ? new JsonObject { ["type"] = "string" } : Cadena(0, productos, "Id real del producto (obligatorio en exhibicion, detalle y precio)."),
                ["fotoId"] = fotos is null ? new JsonObject { ["type"] = "string" } : Cadena(0, fotos, "Id real de una foto de ese mismo producto (obligatorio en exhibicion, detalle y precio)."),
                ["textoPrincipal"] = Cadena(maxPrincipal, descripcion: "Texto breve y comercial. Sin precios, porcentajes, enlaces ni afirmaciones que no estén en los datos del producto."),
                ["textoSecundario"] = Cadena(maxSecundario),
                ["animacionTexto"] = Cadena(0, CatalogoCreativo.AnimacionesTexto.Select(x => x.Id)),
                ["entrada"] = Cadena(0, CatalogoCreativo.Entradas.Select(x => x.Id)),
                ["salida"] = Cadena(0, CatalogoCreativo.Salidas.Select(x => x.Id)),
                ["camara"] = Cadena(0, CatalogoCreativo.Camaras.Select(x => x.Id)),
                ["transicion"] = Cadena(0, CatalogoCreativo.Transiciones.Select(x => x.Id), "Transición hacia la escena siguiente."),
                ["efectos"] = ListaIds(CatalogoCreativo.Efectos.Select(x => x.Id), CatalogoCreativo.MaxEfectosPorEscena),
                ["sonidos"] = ListaIds(CatalogoCreativo.Sonidos.Select(x => x.Id), CatalogoCreativo.MaxSonidosPorEscena),
            },
        };

        return new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["title"] = "StoryboardAnuncio",
            ["description"] = "Storyboard de un anuncio vertical 1080x1920 a 30 FPS. Solo identificadores del catálogo y textos breves. Empieza con hook, incluye llamado y termina con cierre_marca.",
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Enum(["version", "tipoAnuncio", "perfil", "titulo", "duracionSeg", "musica", "escenas", "cta"]),
            ["properties"] = new JsonObject
            {
                ["version"] = new JsonObject { ["type"] = "integer", ["enum"] = new JsonArray(CatalogoCreativo.Version) },
                ["tipoAnuncio"] = Cadena(0, CatalogoCreativo.TiposAnuncio.Select(x => x.Id)),
                ["perfil"] = Cadena(0, CatalogoCreativo.Perfiles.Select(x => x.Id)),
                ["titulo"] = Cadena(60, descripcion: "Nombre corto de la propuesta (no aparece en el video)."),
                ["duracionSeg"] = Numero(CatalogoCreativo.DuracionMinTotal, CatalogoCreativo.DuracionMaxTotal),
                ["musica"] = new JsonObject
                {
                    ["type"] = "object", ["additionalProperties"] = false, ["required"] = Enum(["pista", "volumen"]),
                    ["properties"] = new JsonObject { ["pista"] = Cadena(0, CatalogoCreativo.Musica.Select(x => x.Id)), ["volumen"] = Numero(0, 1) },
                },
                ["escenas"] = new JsonObject { ["type"] = "array", ["minItems"] = 2, ["maxItems"] = CatalogoCreativo.MaxEscenas, ["items"] = escena },
                ["cta"] = new JsonObject
                {
                    ["type"] = "object", ["additionalProperties"] = false, ["required"] = Enum(["texto", "canal"]),
                    ["properties"] = new JsonObject
                    {
                        ["texto"] = Cadena(CatalogoCreativo.MaxTextoCta), ["textoSecundario"] = Cadena(CatalogoCreativo.MaxTextoCtaSecundario),
                        ["canal"] = Cadena(0, CatalogoCreativo.CanalesCta.Select(x => x.Id)),
                    },
                },
            },
        };
    }
}
