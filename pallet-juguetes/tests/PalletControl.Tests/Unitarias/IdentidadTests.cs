using PalletControl.Servicios.Videos;
using PalletControl.Servicios.Videos.Creativo;
using PalletControl.Servicios.Videos.Identidad;
using PalletControl.Servicios.Videos.Storyboard;
using Xunit;

namespace PalletControl.Tests.Unitarias;

/// <summary>Identidad visual (Fase 5): validación, contraste, catálogo y uso en el motor creativo.</summary>
public class IdentidadTests
{
    private static IdentidadVisual Con(Action<IdentidadVisual> cambio) { var i = new IdentidadVisual(); cambio(i); return i; }

    [Fact]
    public void Predeterminada_EsValidaYSinAvisos()
    {
        var r = ValidadorIdentidad.Validar(new IdentidadVisual());
        Assert.True(r.Valido);
        Assert.Empty(r.Avisos);
        Assert.Equal("jugueton", r.Normalizada!.Tipografia);
    }

    [Fact]
    public void Paletas_DelCatalogo_SonValidas()
    {
        foreach (var p in CatalogoCreativo.Paletas)
        {
            var r = ValidadorIdentidad.Validar(Con(i => i.Colores = new ColoresIdentidad { Fondo = p.Fondo, Primario = p.Primario, Secundario = p.Secundario, Acento = p.Acento, Texto = p.Texto }));
            Assert.True(r.Valido, p.Id + ": " + string.Join(" ", r.Errores.Select(e => e.Mensaje)));
            Assert.True(r.Avisos.Count == 0, p.Id + ": " + string.Join(" ", r.Avisos.Select(e => e.Mensaje)));
        }
    }

    [Theory]
    [InlineData("#FFFFFF", "#000000", 21.0)]
    [InlineData("#777777", "#777777", 1.0)]
    [InlineData("#FFFFFF", "#767676", 4.54)] // gris de referencia de WCAG: justo por encima de 4.5
    public void Contraste_Wcag(string a, string b, double esperado) =>
        Assert.Equal(esperado, Math.Round(ValidadorIdentidad.Contraste(a, b), 2));

    [Fact]
    public void Colores_FormatoYContraste()
    {
        var r = ValidadorIdentidad.Validar(Con(i => i.Colores.Fondo = "azul"));
        Assert.False(r.Valido);
        Assert.Contains(r.Errores, e => e.Campo == "colores.fondo");

        r = ValidadorIdentidad.Validar(Con(i => { i.Colores.Fondo = "#222222"; i.Colores.Texto = "#444444"; }));
        Assert.False(r.Valido);
        Assert.Contains(r.Errores, e => e.Campo == "colores.texto" && e.Mensaje.Contains("contraste"));

        r = ValidadorIdentidad.Validar(Con(i => { i.Colores.Acento = "#0A1A40"; i.Colores.Primario = "#EEEEEE"; }));
        Assert.True(r.Valido); // solo recomendaciones
        Assert.Contains(r.Avisos, a => a.Campo == "colores.acento");
        Assert.Contains(r.Avisos, a => a.Campo == "colores.primario");

        r = ValidadorIdentidad.Validar(Con(i => i.Colores.Acento = " #ffd60a "));
        Assert.Equal("#FFD60A", r.Normalizada!.Colores.Acento);
    }

    [Fact]
    public void Catalogos_Cerrados()
    {
        var r = ValidadorIdentidad.Validar(Con(i => { i.Tipografia = "comic-sans"; i.EstiloCierre = "explosion"; }));
        Assert.False(r.Valido);
        Assert.Contains(r.Errores, e => e.Campo == "tipografia");
        Assert.Contains(r.Errores, e => e.Campo == "estiloCierre");
        foreach (var t in CatalogoCreativo.Tipografias)
            Assert.True(ValidadorIdentidad.Validar(Con(i => i.Tipografia = t.Id)).Valido);
        foreach (var c in CatalogoCreativo.EstilosCierre)
            Assert.True(ValidadorIdentidad.Validar(Con(i => i.EstiloCierre = c.Id)).Valido);
    }

    [Theory]
    [InlineData("Envío gratis", "gratuidad")]
    [InlineData("20% de descuento", "porcentaje")]
    [InlineData("Últimas piezas", "existencias")]
    [InlineData("Llama al 5512345678", "números")]
    [InlineData("Visita www.tienda.mx", "enlaces")]
    public void TextosCta_MismasReglasQueLosAnuncios(string texto, string motivo)
    {
        var r = ValidadorIdentidad.Validar(Con(i => i.CtaSecundario = texto));
        Assert.False(r.Valido);
        Assert.Contains(r.Errores, e => e.Campo == "ctaSecundario" && e.Mensaje.Contains(motivo));
        Assert.DoesNotContain(r.Errores, e => e.Mensaje.Contains("datos del producto"));
    }

    [Fact]
    public void TextosCta_VaciosVuelvenAlPredeterminado_YLargoMaximo()
    {
        var r = ValidadorIdentidad.Validar(Con(i => { i.CtaWhatsApp = "   "; i.CtaTelefono = "Márcanos\n hoy"; }));
        Assert.True(r.Valido);
        Assert.Equal(TextosPredeterminados.WhatsApp, r.Normalizada!.CtaWhatsApp);
        Assert.Equal("Márcanos hoy", r.Normalizada.CtaTelefono);
        r = ValidadorIdentidad.Validar(Con(i => i.CtaMensaje = new string('a', CatalogoCreativo.MaxTextoCta + 1)));
        Assert.Contains(r.Errores, e => e.Campo == "ctaMensaje");
    }

    [Fact]
    public void Props_IdentidadInvalidaGuardada_UsaPredeterminada_YLogoEnEscenasRequiereLogo()
    {
        var cfg = new ConfiguracionVideo { NombreComercial = "Mi tienda", WhatsApp = "55 1", Identidad = Con(i => { i.Colores.Texto = "#06102E"; i.LogoEnEscenas = true; i.Tipografia = "elegante"; }) };
        var p = PropsIdentidad.Crear(cfg, null);
        Assert.Equal(new IdentidadVisual().Colores.Texto, p.Colores.Texto); // contraste inválido → predeterminada
        Assert.Equal("jugueton", p.Tipografia);
        Assert.False(p.LogoEnEscenas);

        cfg.Identidad = Con(i => { i.LogoEnEscenas = true; i.Tipografia = "elegante"; i.EstiloCierre = "tarjeta"; });
        p = PropsIdentidad.Crear(cfg, "http://render/logo.png");
        Assert.True(p.LogoEnEscenas);
        Assert.Equal("elegante", p.Tipografia);
        Assert.Equal("tarjeta", p.EstiloCierre);
        Assert.Equal("Mi tienda", p.Nombre);
        Assert.Equal("55 1", p.Contacto.WhatsApp);
    }

    [Fact]
    public void Catalogo_Tipografias_ConFuentesMedidas()
    {
        foreach (var t in CatalogoCreativo.Tipografias)
            foreach (var f in new[] { t.Llamativa, t.Sobria, t.Lectura })
            {
                Assert.InRange(f.AnchoMayus, 0.2m, 0.9m);
                Assert.InRange(f.AnchoMixto, 0.2m, 0.9m);
                Assert.StartsWith("@fontsource/", f.Paquete);
            }
        Assert.Equal("jugueton", CatalogoCreativo.Tipografias[0].Id); // la original va primero (respaldo en Remotion)
    }

    [Fact]
    public void GeneradorPorReglas_UsaLosTextosDeLaIdentidad()
    {
        var ctx = new ContextoValidacion(
            new Dictionary<string, ProductoContexto> { ["p1"] = new("p1", "Robot", "", "Figuras", 100m, false, new HashSet<string> { "f1" }, "f1") },
            new HashSet<string> { "whatsapp" });
        var id = Con(i => { i.CtaWhatsApp = "¡Mándanos mensaje!"; i.CtaSecundario = "Te respondemos pronto"; });
        var sb = GeneradorPorReglas.Generar(new SolicitudCreativa(["p1"], "premium", "producto_individual", 12m, Identidad: id), ctx, 0);
        Assert.Equal("¡Mándanos mensaje!", sb.Cta!.Texto);
        Assert.Equal("Te respondemos pronto", sb.Cta.TextoSecundario);
        Assert.True(ValidadorStoryboard.Validar(sb, ctx).Valido);
    }
}
