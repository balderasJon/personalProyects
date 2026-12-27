using System.Text.Json;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Servicios.Videos.Anuncio;

/// <summary>
/// Rejilla rítmica: ajusta en pocos cuadros la duración de cada escena para que cada cambio de escena (el inicio de la
/// transición, donde suena el «whoosh») y el final del anuncio caigan en un tiempo de la música.
///
/// - Solo con las pistas incluidas, cuyo tempo se conoce (<see cref="PistaMusica.Bpm"/>) y cuyo primer tiempo está en el
///   segundo 0 (las genera <c>video-promos/scripts/generar-audio.mjs</c>). Con música propia o sin música no se cambia nada.
/// - Se elige el tiempo más cercano (ajuste de medio tiempo como máximo: 0.23 s a 128 BPM, 0.33 s a 90 BPM). Si ese no
///   cabe en los límites de la escena, el siguiente (un tiempo como máximo). Siempre se respetan las reglas del validador:
///   duración mínima y máxima de cada tipo de escena, transición de a lo más la mitad de las escenas que une y duración total.
///   Si un ajuste rompería una regla, ese cambio de escena se deja como está.
/// - No modifica el storyboard del usuario: devuelve una copia que solo se usa para dibujar (vista previa y MP4).
/// </summary>
public static class RitmoMusical
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <param name="Alineados">Puntos (cambios de escena y final) que caen en un tiempo de la música, con medio cuadro de tolerancia.</param>
    /// <param name="Puntos">Cambios de escena más el final del anuncio.</param>
    public record Resultado(StoryboardAnuncio Storyboard, int? Bpm, int Alineados, int Puntos);

    public static Resultado Alinear(StoryboardAnuncio original, int fps = CatalogoCreativo.Fps)
    {
        var sb = JsonSerializer.Deserialize<StoryboardAnuncio>(JsonSerializer.Serialize(original, Json), Json)!;
        var escenas = sb.Escenas ?? [];
        var pista = sb.Musica?.Pista;
        var bpm = pista is null or "propia" or "ninguna" ? null : CatalogoCreativo.Musica.FirstOrDefault(m => m.Id == pista)?.Bpm;
        if (bpm is null || escenas.Count < 2) return new(sb, null, 0, escenas.Count);

        var tiempo = fps * 60.0 / bpm.Value; // cuadros por tiempo (no siempre entero: 128 BPM = 14.06)
        var c = escenas.Select(e => (int)Math.Round(e.DuracionSeg * fps, MidpointRounding.AwayFromZero)).ToArray();
        var t = escenas.Select((e, i) => i < escenas.Count - 1 ? CuadrosTransicion(e.Transicion, fps) : 0).ToArray();
        int Min(int i) => (int)Math.Ceiling((CatalogoCreativo.TipoEscenaPorId(escenas[i].Tipo)?.DuracionMin ?? 0) * fps);
        int Max(int i) => (int)Math.Floor((CatalogoCreativo.TipoEscenaPorId(escenas[i].Tipo)?.DuracionMax ?? 99) * fps);
        bool TransicionesCaben(int i) =>
            (i == 0 || t[i - 1] * 2 <= Math.Min(c[i - 1], c[i])) && (i == c.Length - 1 || t[i] * 2 <= Math.Min(c[i], c[i + 1]));

        var inicio = 0;
        for (var i = 0; i < c.Length; i++)
        {
            // Punto a alinear: el inicio de la escena siguiente o, en la última, el final del anuncio.
            var punto = inicio + c[i] - t[i];
            var k = Math.Round(punto / tiempo);
            var mejor = int.MaxValue;
            foreach (var objetivo in new[] { k, k - 1, k + 1 }.Select(x => (int)Math.Round(x * tiempo)).OrderBy(x => Math.Abs(x - punto)))
            {
                var delta = objetivo - punto;
                if (Math.Abs(delta) > tiempo + 1) continue; // el más cercano (≤ medio tiempo) o, si no cabe en los límites, el siguiente
                var nueva = c[i] + delta;
                if (nueva < Min(i) || nueva > Max(i)) continue;
                var antes = c[i];
                c[i] = nueva;
                var ok = TransicionesCaben(i);
                c[i] = antes;
                if (ok) { mejor = nueva; break; }
            }
            if (mejor != int.MaxValue) c[i] = mejor;
            inicio += c[i] - t[i];
        }

        var total = c.Sum() - t.Sum();
        if (total < CatalogoCreativo.DuracionMinTotal * fps || total > CatalogoCreativo.DuracionMaxTotal * fps)
            return new(JsonSerializer.Deserialize<StoryboardAnuncio>(JsonSerializer.Serialize(original, Json), Json)!, bpm, 0, c.Length);
        for (var i = 0; i < c.Length; i++) escenas[i].DuracionSeg = Math.Round((decimal)c[i] / fps, 4);
        var alineados = 0;
        for (int i = 0, p = 0; i < c.Length; i++)
        {
            p += c[i] - t[i];
            if (Math.Abs(p - Math.Round(p / tiempo) * tiempo) <= 0.5 + 1e-9) alineados++;
        }
        sb.DuracionSeg = Math.Round((decimal)total / fps, 2);
        return new(sb, bpm, alineados, c.Length);
    }

    /// <summary>Misma regla que <c>cuadrosTransicion</c> en video-promos/src/storyboard/tipos.ts.</summary>
    public static int CuadrosTransicion(string? id, int fps = CatalogoCreativo.Fps) =>
        (int)Math.Round((CatalogoCreativo.TransicionPorId(id)?.DuracionSeg ?? 0) * fps, MidpointRounding.AwayFromZero);
}
