using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace PalletControl.Tests.Integracion;

/// <summary>Aplicación con una carpeta video-promos de prueba (reproductor construido y audio) fuera del repositorio.</summary>
public class EditorFactory : SinLoginFactory
{
    public string Proyecto => Path.Combine(Carpeta, "video-promos");

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        Directory.CreateDirectory(Path.Combine(Proyecto, "scripts"));
        Directory.CreateDirectory(Path.Combine(Proyecto, "dist", "reproductor", "fuentes"));
        Directory.CreateDirectory(Path.Combine(Proyecto, "public", "audio"));
        File.WriteAllText(Path.Combine(Proyecto, "scripts", "render.mjs"), "// prueba");
        File.WriteAllText(Path.Combine(Proyecto, "dist", "reproductor", "reproductor.js"), "window.PCReproductor={};");
        File.WriteAllText(Path.Combine(Proyecto, "dist", "reproductor", "reproductor.css"), ".x{}");
        File.WriteAllBytes(Path.Combine(Proyecto, "dist", "reproductor", "fuentes", "f-1.woff2"), [1, 2, 3]);
        File.WriteAllBytes(Path.Combine(Proyecto, "public", "audio", "musica-energica.wav"), [4, 5, 6]);
        File.WriteAllText(Path.Combine(Proyecto, "package.json"), "{\"secreto\":true}");
        b.UseSetting("Videos:Proyecto", Proyecto);
    }
}

/// <summary>Editor de anuncios (Fase 6): vista previa validada con datos reales y archivos del reproductor.</summary>
public class AnuncioApiTests : IClassFixture<EditorFactory>
{
    private readonly EditorFactory f;
    public AnuncioApiTests(EditorFactory f) => this.f = f;

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private static async Task<string> Juguete(HttpClient c, string pal, string codigo, string nombre, decimal precio, decimal? precioMexico = null, int fotos = 1)
    {
        var id = (await (await c.PostAsJsonAsync("/api/productos", new { codigo, nombre, categoria = "Figuras", cantidad = 1, palletId = pal, precioObjetivo = precio, precioMexico = precioMexico ?? 0m, caracteristicas = "Juguete de prueba" })).Json(201)).Str("id");
        for (var i = 0; i < fotos; i++)
        {
            using var form = new MultipartFormDataContent();
            var img = new ByteArrayContent(Png);
            img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(img, "imagenes", $"foto{i}.png");
            Assert.True((await c.PostAsync($"/api/productos/{id}/imagenes", form)).IsSuccessStatusCode);
        }
        return id;
    }

    private static async Task<JsonElement> Propuesta(HttpClient c, params string[] ids) =>
        (await (await c.PostAsJsonAsync("/api/videos/creativo/propuestas", new { productos = ids, perfil = "divertido", duracionSeg = 15 })).Json())
            .GetProperty("propuestas")[0].GetProperty("storyboard");

    [Fact]
    public async Task Vista_ArmaLasPropsConDatosRealesYRechazaLoInvalido()
    {
        var c = f.CreateClient();
        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "ED", moneda = "MXN", costoOriginal = 500m, tipoCambio = 1m })).Json(201)).Str("id");
        var a = await Juguete(c, pal, "ED-1", "Tren de madera", 349m, precioMexico: 599m, fotos: 2);
        var b = await Juguete(c, pal, "ED-2", "Pelota saltarina", 99m);
        var sb = await Propuesta(c, a, b);

        var r = await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { a, b }, storyboard = sb, formato = "tiktok" })).Json();
        Assert.True(r.GetProperty("valido").GetBoolean());
        var props = r.GetProperty("props");
        Assert.Equal("tiktok", props.Str("formato"));
        Assert.Equal(200, props.GetProperty("zonaSuperior").GetInt32());
        Assert.Equal(480, props.GetProperty("zonaInferior").GetInt32());
        var prods = props.GetProperty("productos").EnumerateArray().ToList();
        Assert.Equal(2, prods.Count);
        var tren = prods.Single(p => p.Str("id") == a);
        // Precio y comparación salen de la BD, nunca del storyboard.
        Assert.Equal(349m, tren.GetProperty("precio").GetDecimal());
        Assert.Equal(599m, tren.GetProperty("precioAnterior").GetDecimal());
        Assert.Equal("tiendas", tren.Str("tipoPrecioAnterior"));
        var fotos = tren.GetProperty("fotos").EnumerateArray().ToList();
        Assert.Equal(2, fotos.Count);
        Assert.All(fotos, x => Assert.StartsWith("/imagenes/", x.Str("url")));
        var pelota = prods.Single(p => p.Str("id") == b);
        Assert.Equal(JsonValueKind.Null, pelota.GetProperty("precioAnterior").ValueKind);
        // Identidad y audio
        Assert.Equal(JsonValueKind.Null, props.GetProperty("identidad").GetProperty("logoUrl").ValueKind);
        Assert.False(string.IsNullOrEmpty(props.GetProperty("identidad").GetProperty("colores").Str("primario")));

        // Un texto editado con una afirmación no permitida: no hay props, el error apunta a la escena.
        var editado = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(sb.GetRawText())!;
        var escenas = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(editado["escenas"].GetRawText())!;
        escenas[1]["textoPrincipal"] = "Envío gratis hoy";
        var mal = new Dictionary<string, object?>(editado.Select(kv => new KeyValuePair<string, object?>(kv.Key, kv.Value))) { ["escenas"] = escenas };
        var r2 = await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { a, b }, storyboard = mal })).Json();
        Assert.False(r2.GetProperty("valido").GetBoolean());
        Assert.Equal(JsonValueKind.Null, r2.GetProperty("props").ValueKind);
        Assert.Contains(r2.GetProperty("errores").EnumerateArray(), e => e.Str("ruta").StartsWith("escenas[1]"));

        // Formato inexistente y storyboard faltante
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { storyboard = sb, formato = "cine" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { a } })).StatusCode);
    }

    [Fact]
    public async Task Vista_UnJugueteEliminadoDejaDeSerApto()
    {
        var c = f.CreateClient();
        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "ED2", moneda = "MXN", costoOriginal = 500m, tipoCambio = 1m })).Json(201)).Str("id");
        var a = await Juguete(c, pal, "ED-3", "Cubo de colores", 149m);
        var sb = await Propuesta(c, a);
        Assert.True((await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { a }, storyboard = sb })).Json()).GetProperty("valido").GetBoolean());

        Assert.True((await c.DeleteAsync($"/api/productos/{a}")).IsSuccessStatusCode); // ya no existe en la BD
        var r = await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { a }, storyboard = sb })).Json();
        Assert.False(r.GetProperty("valido").GetBoolean());
    }

    [Fact]
    public async Task Editor_SirveSoloLosArchivosDelReproductorYDelAudio()
    {
        var c = f.CreateClient();
        var est = await (await c.GetAsync("/api/videos/editor/estado")).Json();
        Assert.True(est.GetProperty("listo").GetBoolean());

        var js = await c.GetAsync("/api/videos/editor/archivo/reproductor.js");
        Assert.Equal(HttpStatusCode.OK, js.StatusCode);
        Assert.Equal("text/javascript", js.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/videos/editor/archivo/fuentes/f-1.woff2")).StatusCode);
        var wav = await c.GetAsync("/api/videos/editor/public/audio/musica-energica.wav");
        Assert.Equal(HttpStatusCode.OK, wav.StatusCode);
        Assert.Equal("audio/wav", wav.Content.Headers.ContentType!.MediaType);

        foreach (var ruta in new[] { "archivo/..%2F..%2Fpackage.json", "archivo/%2e%2e/%2e%2e/package.json", "public/..%2Fpackage.json", "archivo/no-existe.js", "archivo/%2Fetc%2Fpasswd" })
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/videos/editor/" + ruta)).StatusCode);

    }

    [Fact]
    public async Task Musica_PropiaSeSirveParaLaVistaPreviaYSobreviveASubidasSeguidas()
    {
        var c = f.CreateClient();
        for (var i = 0; i < 2; i++) // dos subidas seguidas (mismo segundo): la música no debe desaparecer
        {
            using var form = new MultipartFormDataContent();
            var wav = new ByteArrayContent([1, 2, 3, 4, 5, 6, 7, 8]);
            wav.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
            form.Add(wav, "archivo", "tema.wav");
            form.Add(new StringContent("si"), "licencia");
            Assert.True((await c.PostAsync("/api/videos/musica", form)).IsSuccessStatusCode);
        }
        var r = await c.GetAsync("/api/videos/musica");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(8, (await r.Content.ReadAsByteArrayAsync()).Length);

        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "ED3", moneda = "MXN", costoOriginal = 500m, tipoCambio = 1m })).Json(201)).Str("id");
        var a = await Juguete(c, pal, "ED-4", "Yoyo luminoso", 59m);
        var sb = await Propuesta(c, a);
        var props = (await (await c.PostAsJsonAsync("/api/videos/anuncios/vista", new { productos = new[] { a }, storyboard = sb })).Json()).GetProperty("props");
        Assert.StartsWith("/api/videos/musica?v=", props.GetProperty("audio").Str("musicaPropiaUrl"));

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync("/api/videos/musica")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/videos/musica")).StatusCode);
    }

    [Fact]
    public void Archivo_RechazaRutasFueraDeLaCarpeta()
    {
        using var _ = f.CreateClient(); // crea la carpeta de prueba
        var baseDir = Path.Combine(f.Proyecto, "dist", "reproductor");
        Assert.NotNull(PalletControl.Endpoints.AnuncioApi.Archivo(baseDir, "reproductor.js"));
        Assert.NotNull(PalletControl.Endpoints.AnuncioApi.Archivo(baseDir, "fuentes/f-1.woff2"));
        Assert.Null(PalletControl.Endpoints.AnuncioApi.Archivo(baseDir, "../../package.json"));
        Assert.Null(PalletControl.Endpoints.AnuncioApi.Archivo(baseDir, Path.Combine(f.Proyecto, "package.json")));
        Assert.Null(PalletControl.Endpoints.AnuncioApi.Archivo(null, "reproductor.js"));
        Assert.Null(PalletControl.Endpoints.AnuncioApi.Archivo(baseDir, ""));
    }
}

/// <summary>Sin el reproductor construido, el editor lo indica (y no falla).</summary>
public class EditorSinConstruirTests : IClassFixture<SinLoginFactory>
{
    private readonly SinLoginFactory f;
    public EditorSinConstruirTests(SinLoginFactory f) => this.f = f;

    [Fact]
    public async Task Estado_IndicaComoConstruirlo()
    {
        var c = f.CreateClient();
        var est = await (await c.GetAsync("/api/videos/editor/estado")).Json();
        if (est.GetProperty("listo").GetBoolean()) return; // en una copia local con «npm install» ya hecho, sí existe
        Assert.False(string.IsNullOrEmpty(est.Str("mensaje")));
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/videos/editor/archivo/reproductor.js")).StatusCode);
    }
}
