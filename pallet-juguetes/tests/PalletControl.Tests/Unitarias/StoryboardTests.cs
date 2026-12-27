using System.Text.Json;
using System.Text.Json.Nodes;
using PalletControl.Servicios.Videos.Storyboard;
using Xunit;

namespace PalletControl.Tests.Unitarias;

/// <summary>Contrato del storyboard: catálogo cerrado, datos reales, textos sin afirmaciones inventadas y tiempos.</summary>
public class StoryboardTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static ContextoValidacion Ctx(bool comparacion = false, bool whatsapp = true) => new(
        new Dictionary<string, ProductoContexto>
        {
            ["p1"] = new("p1", "Robot Max", "Robot con luces y sonidos. Para niños de 3 años en adelante.", "Figuras", 1299m, comparacion, new HashSet<string> { "f1", "f2" }),
            ["p2"] = new("p2", "Carro veloz", "Carro de fricción.", "Vehículos", 450m, false, new HashSet<string> { "f3" }),
        },
        whatsapp ? new HashSet<string> { "whatsapp" } : []);

    private static StoryboardAnuncio Base() => new()
    {
        TipoAnuncio = "producto_individual", Perfil = "explosivo", Titulo = "Robot al rescate",
        Musica = new MusicaStoryboard { Pista = "energica", Volumen = 0.4m },
        Escenas =
        [
            new() { Id = "e1", Tipo = "hook", DuracionSeg = 1.5m, TextoPrincipal = "¿Listo para la aventura?", Transicion = "destello", Efectos = ["rayos"], Sonidos = ["impacto"] },
            new() { Id = "e2", Tipo = "exhibicion", DuracionSeg = 3m, ProductoId = "p1", FotoId = "f1", TextoPrincipal = "Robot Max", Camara = "zoom_in", Entrada = "escala_rebote", Transicion = "zoom" },
            new() { Id = "e3", Tipo = "detalle", DuracionSeg = 3m, ProductoId = "p1", FotoId = "f2", TextoPrincipal = "Luces y sonidos", TextoSecundario = "Para niños de 3 años en adelante", Camara = "paneo_vertical", Transicion = "barrido" },
            new() { Id = "e4", Tipo = "precio", DuracionSeg = 2.5m, ProductoId = "p1", FotoId = "f1", Efectos = ["confeti", "explosion_comic"], Sonidos = ["pop"], Transicion = "corte" },
            new() { Id = "e5", Tipo = "llamado", DuracionSeg = 2m, TextoPrincipal = "¡Pídelo hoy!", Efectos = ["anillo_pulso"], Transicion = "fundido" },
            new() { Id = "e6", Tipo = "cierre_marca", DuracionSeg = 2m },
        ],
        Cta = new LlamadoAccion { Texto = "Escríbenos por WhatsApp", Canal = "whatsapp" },
    };

    private static ResultadoValidacion V(StoryboardAnuncio s, ContextoValidacion? c = null) => ValidadorStoryboard.Validar(s, c ?? Ctx());
    private static void Error(ResultadoValidacion r, string ruta, string fragmento) =>
        Assert.Contains(r.Errores, e => e.Ruta == ruta && e.Mensaje.Contains(fragmento, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void Valido_SeNormalizaYRecalculaLaDuracion()
    {
        var s = Base();
        s.DuracionSeg = 99;
        var r = V(s);
        Assert.True(r.Valido, string.Join(" | ", r.Errores.Select(e => e.Ruta + ": " + e.Mensaje)));
        // 1.5+3+3+2.5+2+2 = 14 − (destello .3 + zoom .4 + barrido .45 + corte 0 + fundido .5) = 12.35
        Assert.Equal(12.35m, r.Normalizado!.DuracionSeg);
        Assert.Contains(r.Avisos, a => a.Ruta == "duracionSeg");
        var e6 = r.Normalizado.Escenas![5];
        Assert.Equal(("aparecer", "ninguna", "estatica", "corte"), (e6.Entrada, e6.Salida, e6.Camara, e6.Transicion));
        Assert.Empty(e6.Efectos!);
        Assert.Equal(1299m, Ctx().Productos["p1"].PrecioAnunciado); // el precio nunca viaja en el storyboard
    }

    [Fact]
    public void CatalogoCerrado_RechazaIdentificadoresDesconocidos()
    {
        var s = Base();
        s.Escenas![1].Entrada = "explotar_pantalla";
        s.Escenas[1].Camara = "dron";
        s.Escenas[2].Efectos = ["javascript:alert(1)"];
        s.Escenas[3].Efectos = ["confeti", "rayos", "destellos"];
        s.Musica!.Pista = "cancion_famosa";
        s.Perfil = "terror";
        var r = V(s);
        Assert.False(r.Valido);
        Assert.Null(r.Normalizado);
        Error(r, "escenas[1].entrada", "no válida");
        Error(r, "escenas[1].camara", "no válida");
        Error(r, "escenas[2].efectos", "no válido");
        Error(r, "escenas[3].efectos", "Máximo 2");
        Error(r, "musica.pista", "no válida");
        Error(r, "perfil", "no válido");
    }

    [Fact]
    public void DatosReales_ProductosYFotosDeLaSeleccion()
    {
        var s = Base();
        s.Escenas![1].FotoId = "f3";          // foto de otro producto
        s.Escenas[2].ProductoId = "p9";       // fuera de la selección
        s.Escenas[3].FotoId = null;           // el precio necesita foto
        var r = V(s);
        Error(r, "escenas[1].fotoId", "no pertenece");
        Error(r, "escenas[2].productoId", "no está en la selección");
        Error(r, "escenas[3].fotoId", "necesita una foto");
    }

    [Theory]
    [InlineData("Solo $999", "símbolos")]
    [InlineData("20% menos", "símbolos")]
    [InlineData("Visita www.tienda.mx", "enlaces")]
    [InlineData("<b>Robot</b>", "marcado")]
    [InlineData("Robot de 5 años", "números")]
    [InlineData("¡Envío gratis!", "afirmar")]
    [InlineData("Últimas piezas", "afirmar")]
    [InlineData("Con garantía total", "afirmar")]
    [InlineData("¡Gran oferta!", "precio de comparación")]
    public void Textos_NoInventanPreciosNiPromocionesNiCaracteristicas(string texto, string fragmento)
    {
        var s = Base();
        s.Escenas![2].TextoPrincipal = texto;
        Error(V(s), "escenas[2].textoPrincipal", fragmento);
    }

    [Fact]
    public void Textos_PermitenLoQueSiEstaEnLosDatos()
    {
        var s = Base();
        s.Escenas![2].TextoPrincipal = "Desde los 3 años";       // el 3 está en la descripción
        s.Escenas[0].TextoPrincipal = "¡Oferta de robot!";        // hay precio de comparación real
        var r = V(s, Ctx(comparacion: true));
        Assert.True(r.Valido, string.Join(" | ", r.Errores.Select(e => e.Ruta + ": " + e.Mensaje)));
    }

    [Fact]
    public void Textos_LongitudMaxima()
    {
        var s = Base();
        s.Escenas![0].TextoPrincipal = new string('a', 33);
        Error(V(s), "escenas[0].textoPrincipal", "Máximo 32");
    }

    [Fact]
    public void Narrativa_GanchoLlamadoYCierre()
    {
        var s = Base();
        s.Escenas!.RemoveAt(4);                         // sin llamado
        (s.Escenas[0], s.Escenas[1]) = (s.Escenas[1], s.Escenas[0]); // no empieza con hook
        var r = V(s);
        Error(r, "escenas[0].tipo", "gancho");
        Error(r, "escenas", "llamado a la acción");

        var c = Base();
        c.TipoAnuncio = "carrusel";
        Error(V(c), "escenas", "al menos 2 juguetes");
        c.Escenas![3].ProductoId = "p2"; c.Escenas[3].FotoId = "f3";
        Assert.True(V(c).Valido);

        var u = Base();
        u.Escenas![3].ProductoId = "p2"; u.Escenas[3].FotoId = "f3";
        Error(V(u), "escenas", "solo puede mostrar un juguete");
    }

    [Fact]
    public void Tiempos_DuracionPorEscenaYTotal()
    {
        var s = Base();
        s.Escenas![0].DuracionSeg = 0.5m;              // el gancho dura entre 1.2 y 3 s
        Error(V(s), "escenas[0].duracionSeg", "entre 1.2 y 3");

        // 1.2 + 2 + 1.5 + 1.5 = 6.2 s; con tres fundidos (0.5 s c/u) quedan 4.7 s < 6 s
        var corto = new StoryboardAnuncio
        {
            TipoAnuncio = "producto_individual", Perfil = "premium",
            Escenas =
            [
                new() { Id = "a", Tipo = "hook", DuracionSeg = 1.2m, TextoPrincipal = "Mira esto", Transicion = "fundido" },
                new() { Id = "b", Tipo = "exhibicion", DuracionSeg = 2m, ProductoId = "p1", FotoId = "f1", TextoPrincipal = "Robot Max", Transicion = "fundido" },
                new() { Id = "c", Tipo = "llamado", DuracionSeg = 1.5m, TextoPrincipal = "Escríbenos", Transicion = "fundido" },
                new() { Id = "d", Tipo = "cierre_marca", DuracionSeg = 1.5m },
            ],
            Cta = new LlamadoAccion { Texto = "Escríbenos", Canal = "mensaje_directo" },
        };
        var r = V(corto);
        Error(r, "duracionSeg", "entre 6 y 60");
        Assert.Contains(r.Avisos, a => a.Mensaje.Contains("ningún precio"));
        // Con cortes secos no hay traslape (dura 6.2 s), pero hacia el cierre la entrada debe ser suave.
        foreach (var e in corto.Escenas!) e.Transicion = "corte";
        Error(V(corto), "escenas[2].transicion", "debe ser suave");
        corto.Escenas![2].Transicion = "destello";
        corto.Escenas[3].DuracionSeg = 1.8m; // 1.2 + 2 + 1.5 + 1.8 − destello 0.3 = 6.2
        Assert.True(V(corto).Valido);
    }

    [Fact]
    public void Transiciones_SinCortesAbruptos()
    {
        var s = Base();
        Assert.True(V(s).Valido);
        // Base tiene 1 corte (precio → llamado); 2 se permiten y con 3 se pasa del máximo.
        s.Escenas![0].Transicion = "corte";
        Assert.True(V(s).Valido);
        s.Escenas[1].Transicion = "corte";
        Error(V(s), "escenas", "3 cortes secos");
    }

    [Fact]
    public void Cta_CanalDebeEstarConfigurado()
    {
        Error(V(Base(), Ctx(whatsapp: false)), "cta.canal", "Configura el WhatsApp");
        var s = Base();
        s.Cta = null;
        Error(V(s), "cta", "Falta el llamado");
    }

    [Fact]
    public void Esquema_UsaElCatalogoYRestringeIdsReales()
    {
        var general = EsquemaStoryboard.Generar();
        var escena = general["properties"]!["escenas"]!["items"]!["properties"]!;
        Assert.Equal(CatalogoCreativo.TiposEscena.Select(t => t.Id), escena["tipo"]!["enum"]!.AsArray().Select(x => x!.GetValue<string>()));
        Assert.Equal(12, escena["efectos"]!["items"]!["enum"]!.AsArray().Count);
        Assert.False(general["additionalProperties"]!.GetValue<bool>());

        var conCtx = EsquemaStoryboard.Generar(Ctx());
        var p = conCtx["properties"]!["escenas"]!["items"]!["properties"]!;
        Assert.Equal(["p1", "p2"], p["productoId"]!["enum"]!.AsArray().Select(x => x!.GetValue<string>()).Order());
        Assert.Equal(["f1", "f2", "f3"], p["fotoId"]!["enum"]!.AsArray().Select(x => x!.GetValue<string>()).Order());
    }

    [Fact]
    public void Catalogo_PerfilesUsanSoloIdsDelCatalogo()
    {
        Assert.Equal(["explosivo", "cinematico", "divertido", "premium"], CatalogoCreativo.Perfiles.Select(p => p.Id));
        Assert.Equal(["HookScene", "ProductShowcaseScene", "ProductDetailScene", "PriceRevealScene", "CallToActionScene", "BrandOutroScene"],
            CatalogoCreativo.TiposEscena.Select(t => t.Componente));
        Assert.True(CatalogoCreativo.Efectos.Length >= 12);
        foreach (var p in CatalogoCreativo.Perfiles)
        {
            Assert.Contains(CatalogoCreativo.Musica, m => m.Id == p.Musica);
            Assert.All(p.Transiciones, x => Assert.Contains(CatalogoCreativo.Transiciones, c => c.Id == x));
            Assert.All(p.Entradas, x => Assert.Contains(CatalogoCreativo.Entradas, c => c.Id == x));
            Assert.All(p.Camaras, x => Assert.Contains(CatalogoCreativo.Camaras, c => c.Id == x));
            Assert.All(p.Efectos, x => Assert.Contains(CatalogoCreativo.Efectos, c => c.Id == x));
            Assert.All(p.AnimacionesTexto, x => Assert.Contains(CatalogoCreativo.AnimacionesTexto, c => c.Id == x));
        }
    }

    /// <summary>
    /// La copia del catálogo que usa Remotion debe ser idéntica a la de C#.
    /// Para regenerarla: CATALOGO_REGENERAR=1 dotnet test --filter Catalogo_CopiaTypeScriptCoincide
    /// </summary>
    [Fact]
    public void Catalogo_CopiaTypeScriptCoincide()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PalletControl.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var ruta = Path.Combine(dir!.FullName, "video-promos", "src", "storyboard", "catalogo.ts");
        var esperado = "// ARCHIVO GENERADO a partir de Servicios/Videos/Storyboard/CatalogoCreativo.cs. No editar a mano.\n" +
            "// Regenerar: CATALOGO_REGENERAR=1 dotnet test --filter Catalogo_CopiaTypeScriptCoincide\n" +
            "export const CATALOGO = " + JsonSerializer.Serialize(CatalogoCreativo.Exportar(), Json).Replace("\r\n", "\n") + " as const;\n";
        if (Environment.GetEnvironmentVariable("CATALOGO_REGENERAR") == "1") File.WriteAllText(ruta, esperado);
        Assert.True(File.Exists(ruta), "Falta " + ruta);
        Assert.Equal(esperado, File.ReadAllText(ruta).Replace("\r\n", "\n"));
    }
}
