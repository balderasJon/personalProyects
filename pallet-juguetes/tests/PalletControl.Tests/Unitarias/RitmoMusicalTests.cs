using PalletControl.Servicios.Videos.Anuncio;
using PalletControl.Servicios.Videos.Creativo;
using PalletControl.Servicios.Videos.Storyboard;
using Xunit;

namespace PalletControl.Tests.Unitarias;

/// <summary>Fase 8: rejilla rítmica. Los cambios de escena y el final caen en un tiempo de la música sin romper el storyboard.</summary>
public class RitmoMusicalTests
{
    private static ContextoValidacion Ctx() => new(
        new Dictionary<string, ProductoContexto>
        {
            ["p1"] = new("p1", "Robot Max", "Robot con luces y sonidos. Para niños de 3 años en adelante.", "Figuras", 1299m, false, new HashSet<string> { "f1", "f2" }, "f1", "Juguetes Acme"),
            ["p2"] = new("p2", "Carro veloz", "Carro de fricción.", "Vehículos", 450m, false, new HashSet<string> { "f3" }, "f3"),
            ["p3"] = new("p3", "Muñeca Sofía", "", "Sin categoría", 799m, false, new HashSet<string> { "f4" }, "f4"),
        },
        new HashSet<string> { "whatsapp" });

    /// <summary>Puntos (inicio de cada escena siguiente y final) en cuadros, igual que AnuncioVideo.tsx.</summary>
    private static List<int> Puntos(StoryboardAnuncio s)
    {
        var r = new List<int>();
        var p = 0;
        for (var i = 0; i < s.Escenas!.Count; i++)
        {
            p += (int)Math.Round(s.Escenas[i].DuracionSeg * 30, MidpointRounding.AwayFromZero)
                 - (i < s.Escenas.Count - 1 ? RitmoMusical.CuadrosTransicion(s.Escenas[i].Transicion) : 0);
            r.Add(p);
        }
        return r;
    }

    private static IEnumerable<StoryboardAnuncio> Storyboards()
    {
        foreach (var perfil in CatalogoCreativo.Perfiles)
            foreach (var tipo in new[] { "producto_individual", "carrusel" })
                foreach (var dur in new[] { 8m, 15m, 30m })
                    for (var v = 0; v < 3; v++)
                        yield return GeneradorPorReglas.Generar(new SolicitudCreativa(tipo == "carrusel" ? ["p1", "p2", "p3"] : ["p1"], perfil.Id, tipo, dur), Ctx(), v);
    }

    [Fact]
    public void Alinea_LosCambiosDeEscenaAlPulso_SinRomperElStoryboard()
    {
        int total = 0, alineados = 0;
        foreach (var sb in Storyboards())
        {
            var antes = System.Text.Json.JsonSerializer.Serialize(sb);
            var r = RitmoMusical.Alinear(sb);
            Assert.Equal(antes, System.Text.Json.JsonSerializer.Serialize(sb)); // el storyboard del usuario no cambia
            var bpm = CatalogoCreativo.Musica.Single(m => m.Id == sb.Musica!.Pista).Bpm;
            Assert.Equal(bpm, r.Bpm);
            var tiempo = 30 * 60.0 / bpm;

            // Lo que se dibuja sigue siendo un storyboard válido, con la misma estructura y textos.
            var v = ValidadorStoryboard.Validar(r.Storyboard, Ctx());
            Assert.True(v.Valido, string.Join(" ", v.Errores.Select(e => e.Ruta + ": " + e.Mensaje)));
            Assert.Equal(sb.Escenas!.Select(e => (e.Id, e.Tipo, e.Transicion, e.TextoPrincipal)), r.Storyboard.Escenas!.Select(e => (e.Id, e.Tipo, e.Transicion, e.TextoPrincipal)));
            // Ajuste máximo: medio tiempo (+1 cuadro de redondeo) por escena
            for (var i = 0; i < sb.Escenas.Count; i++)
                Assert.True(Math.Abs((double)(r.Storyboard.Escenas[i].DuracionSeg - sb.Escenas[i].DuracionSeg)) * 30 <= tiempo + 2, $"{sb.Perfil} escena {i}");
            // Duración total consistente con los cuadros
            var puntos = Puntos(r.Storyboard);
            Assert.Equal(Math.Round(puntos[^1] / 30m, 2), r.Storyboard.DuracionSeg);
            var enPulso = puntos.Count(p => Math.Abs(p - Math.Round(p / tiempo) * tiempo) <= 0.5 + 1e-9);
            Assert.Equal(enPulso, r.Alineados);
            Assert.Equal(sb.Escenas.Count, r.Puntos);
            total += r.Puntos; alineados += r.Alineados;
        }
        // Con las propuestas del motor por reglas, todos los puntos quedan en el pulso.
        var fallas = new List<string>();
        foreach (var sb in Storyboards())
        {
            var r = RitmoMusical.Alinear(sb);
            if (r.Alineados == r.Puntos) continue;
            var tiempo = 30 * 60.0 / r.Bpm!.Value;
            var pts = Puntos(r.Storyboard);
            fallas.Add($"{sb.Perfil} n={sb.Escenas!.Count} dur={sb.DuracionSeg}: " + string.Join(" ", sb.Escenas.Select((e, i) => $"{e.Tipo}:{e.DuracionSeg}->{r.Storyboard.Escenas![i].DuracionSeg}/{e.Transicion}{(Math.Abs(pts[i] - Math.Round(pts[i] / tiempo) * tiempo) <= 0.5 ? "" : "✗")}")));
        }
        Assert.True(fallas.Count == 0, string.Join("\n", fallas.Take(12)));
    }

    [Fact]
    public void SinTempoConocido_NoCambiaNada()
    {
        var sb = GeneradorPorReglas.Generar(new SolicitudCreativa(["p1"], "divertido", "producto_individual", 15m), Ctx(), 0);
        foreach (var pista in new[] { "propia", "ninguna" })
        {
            sb.Musica!.Pista = pista;
            var r = RitmoMusical.Alinear(sb);
            Assert.Null(r.Bpm);
            Assert.Equal(0, r.Alineados);
            Assert.Equal(sb.Escenas!.Select(e => e.DuracionSeg), r.Storyboard.Escenas!.Select(e => e.DuracionSeg));
        }
    }

    [Fact]
    public void RespetaLosLimitesDeCadaEscena()
    {
        // Escenas en su duración mínima: solo pueden alargarse, nunca acortarse por debajo del mínimo.
        var sb = GeneradorPorReglas.Generar(new SolicitudCreativa(["p1"], "cinematico", "producto_individual", 8m), Ctx(), 0);
        foreach (var e in sb.Escenas!) e.DuracionSeg = CatalogoCreativo.TipoEscenaPorId(e.Tipo)!.DuracionMin;
        var r = RitmoMusical.Alinear(sb);
        foreach (var (e, i) in r.Storyboard.Escenas!.Select((e, i) => (e, i)))
        {
            var tipo = CatalogoCreativo.TipoEscenaPorId(e.Tipo)!;
            Assert.InRange(e.DuracionSeg, tipo.DuracionMin, tipo.DuracionMax);
        }
        Assert.True(ValidadorStoryboard.Validar(r.Storyboard, Ctx()).Valido || !ValidadorStoryboard.Validar(sb, Ctx()).Valido);
    }
}
