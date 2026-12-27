using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PalletControl.Tests.Integracion;

/// <summary>
/// Generador de videos: la consulta usa los datos reales de la BD y respeta las reglas
/// (sin foto, sin precio, retirados y agotados no entran; los precios no se modifican).
/// </summary>
public class VideosTests : IClassFixture<SinLoginFactory>
{
    private readonly SinLoginFactory f;
    public VideosTests(SinLoginFactory f) => this.f = f;

    // PNG válido de 1×1.
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private static async Task<string> Juguete(HttpClient c, string pal, string codigo, decimal precio, int cantidad, bool foto,
        string categoria = "Peluches", string? estadoComercial = null, decimal precioMexico = 0)
    {
        var id = (await (await c.PostAsJsonAsync("/api/productos", new
        {
            codigo, nombre = "Juguete " + codigo, categoria, cantidad, palletId = pal, precioObjetivo = precio, precioMexico, estadoComercial,
        })).Json(201)).Str("id");
        if (foto)
        {
            using var form = new MultipartFormDataContent();
            var img = new ByteArrayContent(Png);
            img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(img, "imagenes", "foto.png");
            var r = await c.PostAsync($"/api/productos/{id}/imagenes", form);
            Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        }
        return id;
    }

    private static JsonElement Prod(JsonElement lista, string id) =>
        lista.GetProperty("productos").EnumerateArray().Single(x => x.Str("id") == id);

    [Fact]
    public async Task Catalogo_YSeleccion_RespetanLasReglasDeLaBD()
    {
        var c = f.CreateClient();
        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "Videos", moneda = "MXN", costoOriginal = 1000m, tipoCambio = 1m })).Json(201)).Str("id");
        var ok = await Juguete(c, pal, "V-OK", 299m, 2, foto: true, precioMexico: 450m);
        var sinFoto = await Juguete(c, pal, "V-SF", 199m, 1, foto: false);
        var sinPrecio = await Juguete(c, pal, "V-SP", 0m, 1, foto: true);
        var retirado = await Juguete(c, pal, "V-RT", 150m, 1, foto: true, estadoComercial: "retirado");
        var agotado = await Juguete(c, pal, "V-AG", 120m, 0, foto: true, categoria: "Autos");

        var cat = await (await c.GetAsync("/api/videos/productos")).Json();
        Assert.True(Prod(cat, ok).GetProperty("apto").GetBoolean());
        Assert.Equal(299m, Prod(cat, ok).Dec("precio"));
        Assert.Equal(450m, Prod(cat, ok).Dec("precioTiendas"));
        Assert.StartsWith("/imagenes/", Prod(cat, ok).Str("foto"));
        Assert.Contains("sin_foto", Prod(cat, sinFoto).GetProperty("codigosMotivo").EnumerateArray().Select(x => x.GetString()));
        Assert.Contains("sin_precio", Prod(cat, sinPrecio).GetProperty("codigosMotivo").EnumerateArray().Select(x => x.GetString()));
        Assert.Contains("retirado", Prod(cat, retirado).GetProperty("codigosMotivo").EnumerateArray().Select(x => x.GetString()));
        Assert.Contains("agotado", Prod(cat, agotado).GetProperty("codigosMotivo").EnumerateArray().Select(x => x.GetString()));

        // Video general: solo el apto.
        var gen = await (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "general" })).Json();
        var ids = gen.GetProperty("productos").EnumerateArray().Select(x => x.Str("id")).ToList();
        Assert.Contains(ok, ids);
        Assert.DoesNotContain(sinFoto, ids); Assert.DoesNotContain(sinPrecio, ids); Assert.DoesNotContain(retirado, ids); Assert.DoesNotContain(agotado, ids);

        // Seleccionados: respeta el orden pedido y descarta los no aptos con su motivo.
        var sel = await (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "seleccion", ids = new[] { sinFoto, ok } })).Json();
        Assert.Equal([ok], sel.GetProperty("productos").EnumerateArray().Select(x => x.Str("id")));
        Assert.Equal(sinFoto, sel.GetProperty("descartados")[0].Str("id"));

        // Ofertas: solo con precio de comparación en la BD.
        var of = await (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "ofertas" })).Json();
        Assert.All(of.GetProperty("productos").EnumerateArray(), p => Assert.True(p.Dec("precioTiendas") > p.Dec("precio")));

        // Categoría sin aptos (el único de «Autos» está agotado) → vacío con aviso; incluyendo agotados → entra.
        var autos = await (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "categoria", categoria = "Autos" })).Json();
        Assert.Equal(0, autos.GetProperty("productos").GetArrayLength());
        var autos2 = await (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "categoria", categoria = "Autos", excluirAgotados = false })).Json();
        Assert.Equal(agotado, autos2.GetProperty("productos")[0].Str("id"));

        // Destacados: lista propia del módulo; no toca el producto.
        await (await c.PutAsync($"/api/videos/destacados/{ok}?destacado=true", null)).Json();
        var dest = await (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "general", soloDestacados = true })).Json();
        Assert.Equal([ok], dest.GetProperty("productos").EnumerateArray().Select(x => x.Str("id")));

        // Validaciones.
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "inventada" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/videos/seleccion", new { modalidad = "seleccion" })).StatusCode);

        // El precio del juguete sigue igual (el módulo solo lee).
        var est = await (await c.GetAsync("/api/estado")).Json();
        Assert.Equal(299m, est.GetProperty("productos").EnumerateArray().Single(x => x.Str("id") == ok).Dec("precioObjetivo"));
    }

    [Fact]
    public async Task MediosDelRenderizador_SinTokenValido_NoSeSirven()
    {
        var c = f.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/videos-medios/abc123/imagenes/foto.png")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/videos-medios/abc123/imagenes/..%2Fpallet.db")).StatusCode);
    }
}
