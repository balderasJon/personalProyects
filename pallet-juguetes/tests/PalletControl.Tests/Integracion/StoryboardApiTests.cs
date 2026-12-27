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
                new { id = "l", tipo = "llamado", duracionSeg = 2, textoPrincipal = "¡Pídelo ya!" },
                new { id = "c", tipo = "cierre_marca", duracionSeg = 2 },
            },
            cta = new { texto = "Envíanos un mensaje", canal = "mensaje_directo" },
        };

        var ok = await (await c.PostAsJsonAsync("/api/videos/storyboard/validar", new { productos = new[] { id }, storyboard = Storyboard(foto, "Dinosaurio Rex") })).Json();
        Assert.True(ok.GetProperty("valido").GetBoolean(), ok.ToString());
        Assert.Equal(10.1m, ok.GetProperty("storyboard").Dec("duracionSeg")); // 10.5 − zoom 0.4

        var mal = await (await c.PostAsJsonAsync("/api/videos/storyboard/validar", new { productos = new[] { id }, storyboard = Storyboard("foto-ajena", "Envío gratis hoy") })).Json();
        Assert.False(mal.GetProperty("valido").GetBoolean());
        var rutas = mal.GetProperty("errores").EnumerateArray().Select(e => e.Str("ruta")).ToList();
        Assert.Contains("escenas[1].fotoId", rutas);
        Assert.Contains("escenas[1].textoPrincipal", rutas);

        var noApto = await c.PostAsJsonAsync("/api/videos/storyboard/validar", new { productos = new[] { "no-existe" }, storyboard = Storyboard(foto, "x") });
        Assert.Equal(HttpStatusCode.BadRequest, noApto.StatusCode);
    }
}
