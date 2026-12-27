using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PalletControl.Tests.Integracion;

/// <summary>Endpoints del storyboard: catálogo, esquema y validación contra los productos y fotos reales de la BD.</summary>
public class StoryboardApiTests : IClassFixture<SinLoginFactory>
{
    private readonly SinLoginFactory f;
    public StoryboardApiTests(SinLoginFactory f) => this.f = f;

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Catalogo_Esquema_YValidacionConDatosReales()
    {
        var c = f.CreateClient();
        var cat = await (await c.GetAsync("/api/videos/storyboard/catalogo")).Json();
        Assert.Equal(6, cat.GetProperty("tiposEscena").GetArrayLength());
        Assert.Equal(4, cat.GetProperty("perfiles").GetArrayLength());
        var esq = await c.GetAsync("/api/videos/storyboard/esquema");
        Assert.Equal(HttpStatusCode.OK, esq.StatusCode);
        Assert.Contains("StoryboardAnuncio", await esq.Content.ReadAsStringAsync());

        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "SB", moneda = "MXN", costoOriginal = 500m, tipoCambio = 1m })).Json(201)).Str("id");
        var id = (await (await c.PostAsJsonAsync("/api/productos", new
        {
            codigo = "SB-1", nombre = "Dinosaurio Rex", categoria = "Figuras", cantidad = 2, palletId = pal, precioObjetivo = 349m,
            caracteristicas = "Ruge y camina",
        })).Json(201)).Str("id");
        using (var form = new MultipartFormDataContent())
        {
            var img = new ByteArrayContent(Png);
            img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(img, "imagenes", "foto.png");
            Assert.True((await c.PostAsync($"/api/productos/{id}/imagenes", form)).IsSuccessStatusCode);
        }
        var prods = await (await c.GetAsync("/api/videos/productos")).Json();
        var foto = prods.GetProperty("productos").EnumerateArray().Single(p => p.Str("id") == id).GetProperty("fotos")[0].Str("id");

        object Storyboard(string fotoId, string texto) => new
        {
            version = 1, tipoAnuncio = "producto_individual", perfil = "divertido", titulo = "Rex",
            musica = new { pista = "alegre", volumen = 0.3 },
            escenas = new object[]
            {
                new { id = "h", tipo = "hook", duracionSeg = 1.5, textoPrincipal = "¡Cuidado, ruge!", transicion = "zoom" },
                new { id = "x", tipo = "exhibicion", duracionSeg = 3, productoId = id, fotoId, textoPrincipal = texto, camara = "zoom_in" },
                new { id = "p", tipo = "precio", duracionSeg = 2, productoId = id, fotoId, efectos = new[] { "confeti" } },
                new { id = "l", tipo = "llamado", duracionSeg = 2, textoPrincipal = "¡Pídelo ya!", transicion = "fundido" },
                new { id = "c", tipo = "cierre_marca", duracionSeg = 2 },
            },
            cta = new { texto = "Envíanos un mensaje", canal = "mensaje_directo" },
        };

        var ok = await (await c.PostAsJsonAsync("/api/videos/storyboard/validar", new { productos = new[] { id }, storyboard = Storyboard(foto, "Dinosaurio Rex") })).Json();
        Assert.True(ok.GetProperty("valido").GetBoolean(), ok.ToString());
        Assert.Equal(9.6m, ok.GetProperty("storyboard").Dec("duracionSeg")); // 10.5 − zoom 0.4 − fundido 0.5 (sin transición = corte seco)

        var mal = await (await c.PostAsJsonAsync("/api/videos/storyboard/validar", new { productos = new[] { id }, storyboard = Storyboard("foto-ajena", "Envío gratis hoy") })).Json();
        Assert.False(mal.GetProperty("valido").GetBoolean());
        var rutas = mal.GetProperty("errores").EnumerateArray().Select(e => e.Str("ruta")).ToList();
        Assert.Contains("escenas[1].fotoId", rutas);
        Assert.Contains("escenas[1].textoPrincipal", rutas);

        var noApto = await c.PostAsJsonAsync("/api/videos/storyboard/validar", new { productos = new[] { "no-existe" }, storyboard = Storyboard(foto, "x") });
        Assert.Equal(HttpStatusCode.BadRequest, noApto.StatusCode);
    }
}

/// <summary>Motor creativo de punta a punta con la BD (sin Claude en pruebas: genera por reglas).</summary>
public class CreativoApiTests : IClassFixture<SinLoginFactory>
{
    private readonly SinLoginFactory f;
    public CreativoApiTests(SinLoginFactory f) => this.f = f;

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private async Task<string> Juguete(HttpClient c, string pal, string codigo, string nombre, string desc)
    {
        var id = (await (await c.PostAsJsonAsync("/api/productos", new { codigo, nombre, categoria = "Figuras", cantidad = 1, palletId = pal, precioObjetivo = 299m, caracteristicas = desc })).Json(201)).Str("id");
        using var form = new MultipartFormDataContent();
        var img = new ByteArrayContent(Png);
        img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(img, "imagenes", "foto.png");
        Assert.True((await c.PostAsync($"/api/productos/{id}/imagenes", form)).IsSuccessStatusCode);
        return id;
    }

    [Fact]
    public async Task Propuestas_YRegenerarEscena()
    {
        var c = f.CreateClient();
        var estado = await (await c.GetAsync("/api/videos/creativo/estado")).Json();
        Assert.False(estado.GetProperty("claude").GetBoolean());

        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "CR", moneda = "MXN", costoOriginal = 500m, tipoCambio = 1m })).Json(201)).Str("id");
        var a = await Juguete(c, pal, "CR-1", "Tren de madera", "Tren con vagones de colores");
        var b = await Juguete(c, pal, "CR-2", "Pelota saltarina", "Rebota muy alto");

        var r = await (await c.PostAsJsonAsync("/api/videos/creativo/propuestas", new { productos = new[] { a }, perfil = "premium", duracionSeg = 14 })).Json();
        Assert.Equal("reglas", r.Str("fuente"));
        var props = r.GetProperty("propuestas").EnumerateArray().ToList();
        Assert.Equal(3, props.Count);
        var sb = props[0].GetProperty("storyboard");
        Assert.Equal("premium", sb.Str("perfil"));
        Assert.Equal("producto_individual", sb.Str("tipoAnuncio"));

        var carrusel = await (await c.PostAsJsonAsync("/api/videos/creativo/propuestas", new { productos = new[] { a, b }, perfil = "divertido" })).Json();
        Assert.Equal("carrusel", carrusel.GetProperty("propuestas")[0].GetProperty("storyboard").Str("tipoAnuncio"));

        var regen = await (await c.PostAsJsonAsync("/api/videos/creativo/regenerar-escena", new { productos = new[] { a }, storyboard = sb, escenaId = "hook" })).Json();
        Assert.NotEqual(sb.GetProperty("escenas")[0].GetRawText(), regen.GetProperty("storyboard").GetProperty("escenas")[0].GetRawText());

        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/videos/creativo/propuestas", new { productos = new[] { a }, perfil = "terror" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/videos/creativo/propuestas", new { productos = new[] { a }, duracionSeg = 90 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/videos/creativo/regenerar-escena", new { productos = new[] { a }, storyboard = sb, escenaId = "zzz" })).StatusCode);
    }
}
