using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PalletControl.Tests.Integracion;

/// <summary>Identidad visual por API: catálogo, valores predeterminados, validación, guardado y convivencia con la configuración actual.</summary>
public class IdentidadApiTests : IClassFixture<SinLoginFactory>
{
    private readonly SinLoginFactory f;
    public IdentidadApiTests(SinLoginFactory f) => this.f = f;

    private static object Identidad(string texto = "#FFFFFF", string secundario = "", string tipografia = "elegante") => new
    {
        colores = new { fondo = "#111111", primario = "#2A2A2A", secundario = "#8C6A2F", acento = "#D4AF37", texto },
        tipografia, estiloCierre = "minimalista", logoEnEscenas = true,
        ctaWhatsApp = "¡Mándanos mensaje!", ctaTelefono = "", ctaMensaje = "Escríbenos", ctaSecundario = secundario,
    };

    [Fact]
    public async Task Catalogo_Guardar_YConservar()
    {
        var c = f.CreateClient();
        var cat = await (await c.GetAsync("/api/videos/identidad/catalogo")).Json();
        Assert.Equal(5, cat.GetProperty("tipografias").GetArrayLength());
        Assert.Equal(3, cat.GetProperty("estilosCierre").GetArrayLength());
        Assert.Equal("jugueton", cat.GetProperty("predeterminada").Str("tipografia"));

        // Configuración sin identidad guardada → predeterminada
        var actual = await (await c.GetAsync("/api/videos/identidad")).Json();
        Assert.Equal("#06102E", actual.GetProperty("identidad").GetProperty("colores").Str("fondo"));

        // Validar sin guardar
        var v = await (await c.PostAsJsonAsync("/api/videos/identidad/validar", Identidad(texto: "#222222"))).Json();
        Assert.False(v.GetProperty("valido").GetBoolean());

        // Inválidas: contraste, afirmación, tipografía fuera del catálogo
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync("/api/videos/identidad", Identidad(texto: "#222222"))).StatusCode);
        var mal = await c.PutAsJsonAsync("/api/videos/identidad", Identidad(secundario: "Envío gratis"));
        Assert.Equal(HttpStatusCode.BadRequest, mal.StatusCode);
        Assert.Contains("gratuidad", (await mal.Content.ReadFromJsonAsync<JsonElement>()).Str("mensaje"));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync("/api/videos/identidad", Identidad(tipografia: "comic"))).StatusCode);

        // Válida
        var ok = await (await c.PutAsJsonAsync("/api/videos/identidad", Identidad(secundario: "Te respondemos pronto"))).Json();
        Assert.Equal("Llámanos", ok.GetProperty("identidad").Str("ctaTelefono")); // vacío → predeterminado

        // Guardar la configuración general no borra la identidad, y el estado la incluye
        Assert.True((await c.PutAsJsonAsync("/api/videos/configuracion", new
        {
            nombreComercial = "Tienda", telefono = "", whatsApp = "55 1234 5678", facebook = "", instagram = "", tikTok = "",
            textoIntro = "", cierreTitulo = "", cierreLinea1 = "", cierreLinea2 = "", musica = true, volumenMusica = 0.35m, efectos = true,
            mostrarPrecioTiendas = true, plataformaPrecios = "", segundosPorProducto = 3m, maxProductos = 40,
        })).IsSuccessStatusCode);
        var estado = await (await c.GetAsync("/api/videos/estado")).Json();
        var id = estado.GetProperty("configuracion").GetProperty("identidad");
        Assert.Equal("elegante", id.Str("tipografia"));
        Assert.Equal("minimalista", id.Str("estiloCierre"));
        Assert.Equal("#D4AF37", id.GetProperty("colores").Str("acento"));
        Assert.Equal("Te respondemos pronto", id.Str("ctaSecundario"));
    }
}
