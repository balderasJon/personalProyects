using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PalletControl.Servicios;
using PalletControl.Servicios.Videos.Creativo;
using PalletControl.Servicios.Videos.Storyboard;
using Xunit;

namespace PalletControl.Tests.Unitarias;

/// <summary>Motor creativo con un modelo simulado (sin red): propuestas de Claude, reintento con errores y respaldo por reglas.</summary>
public class MotorCreativoTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static ContextoValidacion Ctx(bool whatsapp = true) => new(
        new Dictionary<string, ProductoContexto>
        {
            ["p1"] = new("p1", "Robot Max", "Robot con luces y sonidos. Para niños de 3 años en adelante.", "Figuras", 1299m, false, new HashSet<string> { "f1", "f2" }, "f1", "Juguetes Acme"),
            ["p2"] = new("p2", "Carro veloz", "Carro de fricción.", "Vehículos", 450m, false, new HashSet<string> { "f3" }, "f3"),
            ["p3"] = new("p3", "Muñeca Sofía", "", "Sin categoría", 799m, false, new HashSet<string> { "f4" }, "f4"),
        },
        whatsapp ? new HashSet<string> { "whatsapp" } : []);

    /// <summary>Modelo simulado: devuelve las respuestas en orden y registra lo que recibió.</summary>
    private sealed class ModeloFalso(bool disponible, params RespuestaModelo[] respuestas) : IModeloCreativo
    {
        private int n;
        public List<(string Sistema, string Usuario, JsonObject Esquema)> Llamadas { get; } = [];
        public bool Disponible => disponible;
        public string Modelo => "modelo-de-prueba";
        public Task<RespuestaModelo> GenerarAsync(string sistema, string usuario, JsonObject esquema, CancellationToken ct)
        {
            Llamadas.Add((sistema, usuario, esquema));
            return Task.FromResult(n < respuestas.Length ? respuestas[n++] : new RespuestaModelo(null, "sin más respuestas"));
        }
    }

    private static MotorCreativo Motor(IModeloCreativo m) => new(m, NullLogger<MotorCreativo>.Instance);
    private static SolicitudCreativa Sol(string perfil = "explosivo", string tipo = "producto_individual", params string[] ids) =>
        new(ids.Length == 0 ? ["p1"] : ids, perfil, tipo, 15m);

    private static object Escena(string id, string tipo, decimal d, string texto = "", string? prod = null, string? foto = null, string tr = "destello") => new
    {
        id, tipo, duracionSeg = d, productoId = prod, fotoId = foto, textoPrincipal = texto, textoSecundario = (string?)null, animacionTexto = "rebote",
        entrada = "escala_rebote", salida = "ninguna", camara = "zoom_in", transicion = tr, efectos = new[] { "rayos" }, sonidos = new[] { "impacto" },
    };

    private static object Propuesta(string gancho, string textoExhibicion = "Robot Max") => new
    {
        version = 1, tipoAnuncio = "producto_individual", perfil = "divertido", titulo = "Ángulo: " + gancho, duracionSeg = 12,
        musica = new { pista = "energica", volumen = 0.4 },
        escenas = new[]
        {
            Escena("h", "hook", 1.6m, gancho, tr: "zoom"), Escena("x", "exhibicion", 3m, textoExhibicion, "p1", "f1"),
            Escena("d", "detalle", 3m, "Con luces y sonidos", "p1", "f2"), Escena("p", "precio", 2.5m, "", "p1", "f1"),
            Escena("l", "llamado", 2m, "¡Pídelo ya!"), Escena("c", "cierre_marca", 2m),
        },
        cta = new { texto = "Escríbenos por WhatsApp", textoSecundario = (string?)null, canal = "whatsapp" },
    };

    private static RespuestaModelo Resp(params object[] propuestas) => new(JsonSerializer.Serialize(new { propuestas }, Json), null);

    [Fact]
    public async Task Claude_TresPropuestasValidas_SeUsanTalCual()
    {
        var m = new ModeloFalso(true, Resp(Propuesta("¿Listo para la aventura?"), Propuesta("Mira quién llegó"), Propuesta("El robot que brilla")));
        var r = await Motor(m).PropuestasAsync(Sol(), Ctx());
        Assert.Equal("claude", r.Fuente);
        Assert.Equal(3, r.Propuestas.Count);
        Assert.All(r.Propuestas, p => Assert.Equal("claude", p.Fuente));
        Assert.All(r.Propuestas, p => Assert.Equal("explosivo", p.Storyboard.Perfil)); // el perfil pedido manda
        Assert.Single(m.Llamadas);
        // Al modelo no se le envían precios
        Assert.DoesNotContain("1299", m.Llamadas[0].Usuario);
        Assert.Contains("\"tienePrecioComparacion\":false", m.Llamadas[0].Usuario);
    }

    [Fact]
    public async Task Claude_PropuestaInvalida_SeReintentaConErrores_YLuegoReglas()
    {
        var m = new ModeloFalso(true,
            Resp(Propuesta("¡Envío gratis hoy!"), Propuesta("Mira quién llegó"), Propuesta("Solo $999", "Robot Max")),
            Resp(Propuesta("Robot de 10 años")));
        var r = await Motor(m).PropuestasAsync(Sol(), Ctx());
        Assert.Equal(2, m.Llamadas.Count);
        Assert.Contains("no pasaron la validación", m.Llamadas[1].Usuario);
        Assert.Contains("escenas[0].textoPrincipal", m.Llamadas[1].Usuario);
        Assert.Equal("mixta", r.Fuente);
        Assert.Equal(3, r.Propuestas.Count);
        Assert.Equal(1, r.Propuestas.Count(p => p.Fuente == "claude"));
        Assert.All(r.Propuestas, p => Assert.True(ValidadorStoryboard.Validar(p.Storyboard, Ctx()).Valido));
    }

    [Fact]
    public async Task Claude_ElLlamadoLoDefineLaIdentidad()
    {
        var m = new ModeloFalso(true, Resp(Propuesta("¿Listo para la aventura?"), Propuesta("Mira quién llegó"), Propuesta("El robot que brilla")));
        var id = new PalletControl.Servicios.Videos.Identidad.IdentidadVisual { CtaWhatsApp = "¡Mándanos un mensaje!", CtaSecundario = "Te respondemos pronto" };
        var r = await Motor(m).PropuestasAsync(Sol() with { Identidad = id }, Ctx());
        Assert.Equal("claude", r.Fuente);
        Assert.All(r.Propuestas, p => Assert.Equal("¡Mándanos un mensaje!", p.Storyboard.Cta!.Texto));
        Assert.All(r.Propuestas, p => Assert.Equal("Te respondemos pronto", p.Storyboard.Cta!.TextoSecundario));
    }

    [Fact]
    public async Task Claude_Falla_SeUsanReglasConAviso()
    {
        var m = new ModeloFalso(true, new RespuestaModelo(null, "Claude está saturado por ahora."));
        var r = await Motor(m).PropuestasAsync(Sol(), Ctx());
        Assert.Equal("reglas", r.Fuente);
        Assert.Equal(3, r.Propuestas.Count);
        Assert.Contains("Claude está saturado por ahora.", r.Avisos);
    }

    [Fact]
    public async Task SinClaude_NoSeLlamaAlModelo()
    {
        var m = new ModeloFalso(false);
        var r = await Motor(m).PropuestasAsync(Sol(), Ctx());
        Assert.Empty(m.Llamadas);
        Assert.Equal("reglas", r.Fuente);
        Assert.Null(r.Modelo);
    }

    [Theory]
    [InlineData("explosivo")]
    [InlineData("cinematico")]
    [InlineData("divertido")]
    [InlineData("premium")]
    public async Task Reglas_TresPropuestasValidasYDistintas_PorPerfil(string perfil)
    {
        foreach (var (tipo, ids) in new[] { ("producto_individual", new[] { "p1" }), ("producto_individual", new[] { "p3" }), ("carrusel", new[] { "p1", "p2", "p3" }) })
        {
            foreach (var whatsapp in new[] { true, false })
            {
                var ctx = Ctx(whatsapp);
                var r = await Motor(new ModeloFalso(false)).PropuestasAsync(Sol(perfil, tipo, ids), ctx);
                Assert.Equal(3, r.Propuestas.Count);
                Assert.Equal(3, r.Propuestas.Select(p => p.Storyboard.Escenas![0].TextoPrincipal).Distinct().Count());
                foreach (var p in r.Propuestas)
                {
                    var v = ValidadorStoryboard.Validar(p.Storyboard, ctx);
                    Assert.True(v.Valido, string.Join(" | ", v.Errores.Select(e => e.Ruta + ": " + e.Mensaje)));
                    Assert.Equal(perfil, p.Storyboard.Perfil);
                    Assert.Equal(tipo, p.Storyboard.TipoAnuncio);
                    Assert.InRange(p.Storyboard.DuracionSeg, 10m, 20m);
                    Assert.Equal(whatsapp ? "whatsapp" : "mensaje_directo", p.Storyboard.Cta!.Canal);
                }
            }
        }
    }

    [Fact]
    public async Task Regenerar_ConClaude_SoloCambiaEsaEscena()
    {
        var actual = (await Motor(new ModeloFalso(false)).PropuestasAsync(Sol(), Ctx())).Propuestas[0].Storyboard;
        var nueva = Escena("hook", "detalle", 2.4m, "¿Quién quiere jugar?", tr: "destello"); // el tipo lo fija el motor
        var m = new ModeloFalso(true, new RespuestaModelo(JsonSerializer.Serialize(nueva, Json), null));
        var r = await Motor(m).RegenerarEscenaAsync(actual, "hook", "más divertido", Ctx());
        Assert.Equal("claude", r.Fuente);
        Assert.Equal("¿Quién quiere jugar?", r.Storyboard.Escenas![0].TextoPrincipal);
        Assert.Equal("hook", r.Storyboard.Escenas[0].Tipo);
        Assert.Equal(actual.Escenas!.Skip(1).Select(e => JsonSerializer.Serialize(e, Json)), r.Storyboard.Escenas.Skip(1).Select(e => JsonSerializer.Serialize(e, Json)));
        Assert.Contains("más divertido", m.Llamadas[0].Usuario);
        var esquema = m.Llamadas[0].Esquema.ToJsonString();
        Assert.DoesNotContain("maxLength", esquema);
        Assert.Contains("\"enum\":[\"hook\"]", esquema);
    }

    [Fact]
    public async Task Regenerar_SinClaude_VarianteValidaYDistinta()
    {
        var motor = Motor(new ModeloFalso(false));
        var actual = (await motor.PropuestasAsync(Sol(), Ctx())).Propuestas[0].Storyboard;
        foreach (var e in actual.Escenas!)
        {
            var r = await motor.RegenerarEscenaAsync(actual, e.Id!, null, Ctx());
            Assert.Equal("reglas", r.Fuente);
            var antes = JsonSerializer.Serialize(e, Json);
            var despues = JsonSerializer.Serialize(r.Storyboard.Escenas!.Single(x => x.Id == e.Id), Json);
            Assert.NotEqual(antes, despues);
        }
        await Assert.ThrowsAsync<ErrorNegocio>(() => motor.RegenerarEscenaAsync(actual, "no-existe", null, Ctx()));
    }

    [Fact]
    public void EsquemaParaModelo_SinRestriccionesNoAdmitidas_YTodoObligatorio()
    {
        var e = MotorCreativo.EsquemaPropuestas(Ctx());
        var texto = e.ToJsonString();
        foreach (var k in new[] { "maxLength", "minimum", "maximum", "pattern", "maxItems", "minItems", "uniqueItems", "$schema" })
            Assert.DoesNotContain($"\"{k}\"", texto);
        var escena = e["properties"]!["propuestas"]!["items"]!["properties"]!["escenas"]!["items"]!;
        var requeridas = escena["required"]!.AsArray().Select(x => x!.GetValue<string>()).ToHashSet();
        Assert.Equal(escena["properties"]!.AsObject().Select(p => p.Key).ToHashSet(), requeridas);
        Assert.Contains("null", escena["properties"]!["productoId"]!.ToJsonString());
        Assert.Contains("\"f4\"", escena["properties"]!["fotoId"]!.ToJsonString());
    }

    [Fact]
    public void ModeloClaude_SinHabilitar_NoEstaDisponible()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Videos:Claude:Habilitado"] = "false", ["Videos:Claude:ApiKey"] = "x" }).Build();
        var m = new ModeloClaude(cfg, NullLogger<ModeloClaude>.Instance);
        Assert.False(m.Disponible);
        Assert.Equal(ModeloClaude.ModeloPredeterminado, m.Modelo);
        var con = new ModeloClaude(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Videos:Claude:ApiKey"] = "x", ["Videos:Claude:Modelo"] = "otro" }).Build(), NullLogger<ModeloClaude>.Instance);
        Assert.True(con.Disponible);
        Assert.Equal("otro", con.Modelo);
    }

    [Fact]
    public void Reglas_SinCortesAbruptos_EnTodosLosPerfiles()
    {
        foreach (var perfil in CatalogoCreativo.Perfiles)
            foreach (var tipo in new[] { "producto_individual", "carrusel" })
                for (var v = 0; v < 6; v++)
                {
                    var ids = tipo == "carrusel" ? new[] { "p1", "p2", "p3" } : new[] { "p1" };
                    var sb = GeneradorPorReglas.Generar(new SolicitudCreativa(ids, perfil.Id, tipo, 15m), Ctx(), v);
                    var e = sb.Escenas!;
                    Assert.True(e.Take(e.Count - 1).Count(x => x.Transicion == "corte") <= CatalogoCreativo.MaxCortesSecos, $"{perfil.Id}/{tipo}/{v}");
                    Assert.NotEqual("corte", e[^2].Transicion);
                    Assert.True(ValidadorStoryboard.Validar(sb, Ctx()).Valido, $"{perfil.Id}/{tipo}/{v}");
                    // Regenerar cualquier escena tampoco agrega cortes de más
                    for (var k = 0; k < e.Count; k++)
                    {
                        var copia = JsonSerializer.Deserialize<StoryboardAnuncio>(JsonSerializer.Serialize(sb, Json), Json)!;
                        copia.Escenas![k] = GeneradorPorReglas.Variante(copia.Escenas[k], copia, Ctx(), v);
                        Assert.True(copia.Escenas.Take(copia.Escenas.Count - 1).Count(x => x.Transicion == "corte") <= CatalogoCreativo.MaxCortesSecos);
                        Assert.NotEqual("corte", copia.Escenas[^2].Transicion);
                    }
                }
    }
}
