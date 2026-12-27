using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace PalletControl.Tests.Integracion;

/// <summary>
/// Generador simulado: un render.mjs de prueba que no usa Remotion ni Chrome. Escribe un «MP4» y la medición del archivo,
/// para probar de punta a punta la cola, la verificación del formato y el rechazo de archivos fuera de especificación.
/// Si el título del anuncio contiene «25FPS», informa 25 FPS (archivo fuera de especificación).
/// </summary>
public class ExportacionFactory : SinLoginFactory
{
    public string Proyecto => Path.Combine(Carpeta, "video-promos");

    private const string RenderFalso = """
        import { readFileSync, writeFileSync } from 'node:fs';
        const arg = (n) => { const i = process.argv.indexOf('--' + n); return i > 0 ? process.argv[i + 1] : undefined; };
        const { composicion, props } = JSON.parse(readFileSync(arg('entrada'), 'utf8'));
        const escala = Number(arg('escala') || 1);
        const fotos = (props.productos || []).flatMap((p) => p.fotos || []);
        if (composicion !== 'Anuncio' || fotos.length === 0 || !fotos.every((f) => f.url.includes('/videos-medios/'))) {
          console.log('ERROR Props inesperadas: ' + JSON.stringify(fotos)); process.exit(1);
        }
        console.log('ETAPA Renderizando'); console.log('PROGRESO 0.5'); console.log('PROGRESO 1');
        writeFileSync(arg('salida'), Buffer.alloc(2048, 7));
        const seg = props.storyboard.duracionSeg;
        const fps = String(props.storyboard.titulo).includes('25FPS') ? 25 : 30;
        console.log('VERIFICACION ' + JSON.stringify({ esperadoSeg: seg,
          video: { codec: 'h264', ancho: 1080 * escala, alto: 1920 * escala, fps, pixeles: 'yuv420p', color: 'bt709', inicio: 0, duracion: seg },
          audio: { codec: 'aac', muestreo: 48000, canales: 2, inicio: 0, duracion: seg }, duracion: seg }));
        console.log('ETAPA Listo');
        """;

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        Directory.CreateDirectory(Path.Combine(Proyecto, "scripts"));
        Directory.CreateDirectory(Path.Combine(Proyecto, "node_modules", "remotion"));
        File.WriteAllText(Path.Combine(Proyecto, "scripts", "render.mjs"), RenderFalso);
        b.UseSetting("Videos:Proyecto", Proyecto);
    }
}

/// <summary>Fase 7: revisión de calidad en el editor y exportación MP4 verificada.</summary>
public class ExportacionTests : IClassFixture<ExportacionFactory>
{
    private readonly ExportacionFactory f;
    public ExportacionTests(ExportacionFactory f) => this.f = f;

    private static byte[] Png(int w, int h)
    {
        // PNG válido de 1×1 con la cabecera IHDR cambiada: el inspector solo lee la cabecera.
        var b = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        b[16] = (byte)(w >> 24); b[17] = (byte)(w >> 16); b[18] = (byte)(w >> 8); b[19] = (byte)w;
        b[20] = (byte)(h >> 24); b[21] = (byte)(h >> 16); b[22] = (byte)(h >> 8); b[23] = (byte)h;
        return b;
    }

    private static async Task<string> Juguete(HttpClient c, string codigo, int lado)
    {
        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "EX-" + codigo, moneda = "MXN", costoOriginal = 500m, tipoCambio = 1m })).Json(201)).Str("id");
        var id = (await (await c.PostAsJsonAsync("/api/productos", new { codigo, nombre = "Robot " + codigo, categoria = "Figuras", cantidad = 1, palletId = pal, precioObjetivo = 249m, caracteristicas = "Juguete de prueba" })).Json(201)).Str("id");
        using var form = new MultipartFormDataContent();
        var img = new ByteArrayContent(Png(lado, lado * 3 / 4));
        img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(img, "imagenes", "foto.png");
        Assert.True((await c.PostAsync($"/api/productos/{id}/imagenes", form)).IsSuccessStatusCode);
        return id;
    }

    private static async Task<JsonNode> Propuesta(HttpClient c, string id) =>
        JsonNode.Parse((await (await c.PostAsJsonAsync("/api/videos/creativo/propuestas", new { productos = new[] { id }, perfil = "divertido", duracionSeg = 15 })).Json())
            .GetProperty("propuestas")[0].GetProperty("storyboard").GetRawText())!;

    private static async Task<JsonElement> Esperar(HttpClient c, string id)
    {
        for (var i = 0; i < 200; i++)
        {
            var t = await (await c.GetAsync($"/api/videos/trabajos/{id}")).Json();
            if (t.Str("estado") is "listo" or "error" or "cancelado") return t;
            await Task.Delay(100);
        }
        throw new TimeoutException("El trabajo no terminó.");
    }

    private static Dictionary<string, JsonElement> Revisiones(JsonElement calidad) =>
        calidad.GetProperty("revisiones").EnumerateArray().ToDictionary(x => x.Str("id"));

    [Fact]
    public async Task Vista_IncluyeLaRevisionDeCalidad()
    {
        var c = f.CreateClient();
        var nitida = await Juguete(c, "EX-1", 1200);
        var r = await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { nitida }, storyboard = await Propuesta(c, nitida) })).Json();
        Assert.True(r.GetProperty("valido").GetBoolean());
        var cal = r.GetProperty("calidad");
        Assert.True(cal.GetProperty("apto").GetBoolean());
        var revs = Revisiones(cal);
        Assert.Equal(["fotos", "identidad", "legibilidad", "transiciones", "audio", "cierre", "formato"], revs.Keys.ToArray());
        Assert.Equal("ok", revs["fotos"].Str("estado"));

        // Foto pequeña: aviso que no bloquea
        var chica = await Juguete(c, "EX-2", 500);
        var r2 = await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { chica }, storyboard = await Propuesta(c, chica) })).Json();
        Assert.True(r2.GetProperty("calidad").GetProperty("apto").GetBoolean());
        var fotos = Revisiones(r2.GetProperty("calidad"))["fotos"];
        Assert.Equal("aviso", fotos.Str("estado"));
        Assert.Contains("500×375", fotos.GetProperty("problemas")[0].GetString());
    }

    [Fact]
    public async Task Generar_ExportaYVerificaElArchivo()
    {
        var c = f.CreateClient();
        var id = await Juguete(c, "EX-3", 1200);
        var sb = await Propuesta(c, id);
        sb["titulo"] = "Robot listo para jugar";

        var r = await c.PostAsJsonAsync("/api/videos/anuncios/generar", new { productos = new[] { id }, storyboard = sb, formato = "tiktok" });
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        var trabajo = (await r.Json(202)).Str("id");
        var t = await Esperar(c, trabajo);
        Assert.True(t.Str("estado") == "listo", t.ToString());
        Assert.Equal("anuncio", t.Str("modalidad"));
        Assert.Equal("Robot listo para jugar", t.Str("titulo"));
        var archivo = t.GetProperty("calidad").EnumerateArray().Single(x => x.Str("id") == "archivo");
        Assert.Equal("ok", archivo.Str("estado"));
        Assert.StartsWith("1080×1920, 30 FPS, H.264 yuv420p, BT709, audio AAC 48 kHz.", archivo.Str("resumen"));
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/videos/trabajos/{trabajo}/archivo")).StatusCode);

        // Historial: título y calidad
        var h = (await (await c.GetAsync("/api/videos/historial")).Json()).EnumerateArray().Single(x => x.Str("id") == trabajo);
        Assert.Equal("Anuncio publicitario", h.Str("modalidadNombre"));
        Assert.Equal("Robot listo para jugar", h.Str("titulo"));
        Assert.Equal(8, h.GetProperty("calidad").GetArrayLength()); // 7 revisiones previas + archivo

        // Vista previa en video: media resolución, también verificada
        var p = await (await c.PostAsJsonAsync("/api/videos/anuncios/generar", new { productos = new[] { id }, storyboard = sb, vistaPrevia = true })).Json(202);
        var tp = await Esperar(c, p.Str("id"));
        Assert.Equal("listo", tp.Str("estado"));
        Assert.StartsWith("540×960", tp.GetProperty("calidad").EnumerateArray().Single(x => x.Str("id") == "archivo").Str("resumen"));
    }

    [Fact]
    public async Task Generar_ArchivoFueraDeEspecificacion_NoSeEntrega()
    {
        var c = f.CreateClient();
        var id = await Juguete(c, "EX-4", 1200);
        var sb = await Propuesta(c, id);
        sb["titulo"] = "Prueba 25FPS";
        var trabajo = (await (await c.PostAsJsonAsync("/api/videos/anuncios/generar", new { productos = new[] { id }, storyboard = sb })).Json(202)).Str("id");
        var t = await Esperar(c, trabajo);
        Assert.Equal("error", t.Str("estado"));
        Assert.Contains("no cumple el formato de exportación", t.Str("error"));
        Assert.Contains("25 FPS", t.Str("error"));
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/videos/trabajos/{trabajo}/archivo")).StatusCode);
        Assert.Empty(Directory.GetFiles(Path.Combine(f.Carpeta), $"*{trabajo}.mp4", SearchOption.AllDirectories)); // se borró
    }

    [Fact]
    public async Task Generar_RechazaAnunciosInvalidosONoAptos()
    {
        var c = f.CreateClient();
        var id = await Juguete(c, "EX-5", 1200);
        var sb = await Propuesta(c, id);

        // Storyboard inválido: 400 con los errores y sin encolar nada
        var mal = sb.DeepClone();
        mal["escenas"]![1]!["textoPrincipal"] = "Envío gratis hoy";
        var r = await c.PostAsJsonAsync("/api/videos/anuncios/generar", new { productos = new[] { id }, storyboard = mal });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await r.Json(400);
        Assert.StartsWith("Corrige el anuncio antes de exportarlo", j.Str("mensaje"));
        Assert.NotEmpty(j.GetProperty("errores").EnumerateArray());

        // Un texto que no se leería (contraste) ni siquiera se puede guardar en la identidad; la revisión de calidad
        // lo vuelve a comprobar antes de exportar (CalidadTests.Cierre_Audio_E_Identidad).
        var ident = await (await c.GetAsync("/api/videos/identidad")).Json();
        var ilegible = JsonNode.Parse(ident.GetProperty("identidad").GetRawText())!;
        ilegible["colores"]!["texto"] = "#FFFF00";
        ilegible["colores"]!["fondo"] = "#FFFFFF";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync("/api/videos/identidad", ilegible)).StatusCode);
    }
}

/// <summary>Sin Node o sin dependencias del generador, exportar responde 503 con el motivo.</summary>
public class ExportacionSinGeneradorTests : IClassFixture<EditorFactory>
{
    private readonly EditorFactory f;
    public ExportacionSinGeneradorTests(EditorFactory f) => this.f = f;

    [Fact]
    public async Task Generar_SinDependencias_Responde503()
    {
        var c = f.CreateClient();
        var r = await c.PostAsJsonAsync("/api/videos/anuncios/generar", new { productos = new[] { "x" }, storyboard = new { titulo = "x" } });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
        Assert.Contains("npm install", (await r.Json(503)).Str("mensaje"));
    }
}
