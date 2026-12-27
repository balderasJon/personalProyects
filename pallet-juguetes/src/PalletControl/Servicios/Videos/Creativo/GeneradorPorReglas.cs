using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Servicios.Videos.Creativo;

/// <summary>
/// Motor creativo sin IA: arma propuestas de storyboard con reglas fijas. Se usa cuando Claude no está configurado,
/// no responde o sus propuestas no pasan la validación. Los textos salen de frases neutras (sin afirmaciones comerciales)
/// o de los datos reales del producto (nombre, categoría, descripción); el validador revisa el resultado igual que con Claude.
/// </summary>
public static class GeneradorPorReglas
{
    /// <summary>Ganchos neutros: preguntas o invitaciones que no afirman nada sobre el producto.</summary>
    private static readonly string[][] Ganchos =
    [
        ["¿Buscas un regalo?", "¡Mira esto!", "¿Listo para jugar?"],
        ["¡Hora de jugar!", "¿Ya lo viste?", "Elige tu favorito"],
        ["¡Atención!", "Mira lo que tenemos", "¿Te lo vas a perder?"],
    ];

    private static readonly string[] Llamados = ["¡Pídelo ya!", "¡Escríbenos hoy!", "¡Aparta el tuyo!"];
    private static readonly string[] Precios = ["Llévatelo por", "Tuyo por", ""];

    public static List<StoryboardAnuncio> Propuestas(SolicitudCreativa s, ContextoValidacion ctx, int cantidad = 3) =>
        Enumerable.Range(0, cantidad).Select(v => Generar(s, ctx, v)).ToList();

    public static StoryboardAnuncio Generar(SolicitudCreativa s, ContextoValidacion ctx, int variante)
    {
        var perfil = CatalogoCreativo.PerfilPorId(s.Perfil) ?? CatalogoCreativo.Perfiles[0];
        var productos = s.ProductoIds.Where(ctx.Productos.ContainsKey).Select(id => ctx.Productos[id]).ToList();
        var carrusel = s.TipoAnuncio == "carrusel" && productos.Count > 1;
        if (!carrusel) productos = productos.Take(1).ToList();
        else productos = productos.Take(5).ToList(); // 3 escenas fijas + 2 por juguete ≤ 14
        var v = variante;
        int n = 0, indice = 0;
        string Elegir(string[] lista) => lista[(v + n++) % lista.Length];
        EscenaStoryboard Escena(string id, string tipo, decimal dur, string texto = "", string secundario = "", ProductoContexto? p = null, string? foto = null)
        {
            var i = indice++;
            return new EscenaStoryboard
            {
                Id = id, Tipo = tipo, DuracionSeg = dur, ProductoId = p?.Id, FotoId = foto, TextoPrincipal = texto, TextoSecundario = secundario,
                AnimacionTexto = perfil.AnimacionesTexto[(v + i) % perfil.AnimacionesTexto.Length],
                Entrada = perfil.Entradas[(v + i) % perfil.Entradas.Length],
                Salida = "ninguna",
                Camara = tipo is "hook" or "llamado" or "cierre_marca" ? "estatica" : perfil.Camaras[(v + i) % perfil.Camaras.Length],
                Transicion = perfil.Transiciones[(v + i) % perfil.Transiciones.Length],
                Efectos = [perfil.Efectos[(v + i) % perfil.Efectos.Length]],
                Sonidos = [],
            };
        }

        var escenas = new List<EscenaStoryboard>();
        var gancho = Ganchos[v % Ganchos.Length][productos.Count == 0 ? 0 : (v + productos[0].Nombre.Length) % 3];
        var hook = Escena("hook", "hook", 1.6m, gancho);
        hook.Sonidos = [perfil.Intensidad >= 3 ? "impacto" : "destello"];
        escenas.Add(hook);

        var k = 0;
        foreach (var p in productos)
        {
            k++;
            var foto = p.FotoPrincipal ?? p.FotoIds.First();
            var otra = p.FotoIds.FirstOrDefault(f => f != foto) ?? foto;
            var ex = Escena($"exhibicion-{k}", "exhibicion", carrusel ? 2.4m : 3m, Recortar(p.Nombre, 40), carrusel ? "" : Recortar(p.Marca, 60), p, foto);
            ex.Sonidos = ["whoosh"];
            escenas.Add(ex);
            var detalle = carrusel ? null : FraseDetalle(p);
            if (detalle is not null) escenas.Add(Escena($"detalle-{k}", "detalle", 2.8m, detalle, "", p, otra));
            var pr = Escena($"precio-{k}", "precio", 2.2m, carrusel ? "" : Elegir(Precios), "", p, foto);
            pr.Efectos = [perfil.Intensidad >= 2 ? "confeti" : "brillo_barrido"];
            pr.Sonidos = ["pop"];
            escenas.Add(pr);
        }

        var canal = ctx.CanalesConfigurados.Contains("whatsapp") ? "whatsapp" : ctx.CanalesConfigurados.Contains("telefono") ? "telefono" : "mensaje_directo";
        var llamado = Escena("llamado", "llamado", 2m, Llamados[v % Llamados.Length]);
        llamado.Efectos = ["anillo_pulso"];
        llamado.Sonidos = ["clic"];
        escenas.Add(llamado);
        var cierre = Escena("cierre", "cierre_marca", 2m);
        cierre.Efectos = ["particulas"];
        cierre.Sonidos = ["tada"];
        cierre.Transicion = "corte";
        escenas.Add(cierre);

        SinCortesAbruptos(escenas, perfil);
        AjustarDuracion(escenas, s.DuracionSeg);
        return new StoryboardAnuncio
        {
            TipoAnuncio = carrusel ? "carrusel" : "producto_individual",
            Perfil = perfil.Id,
            Titulo = $"Propuesta {v + 1}: «{gancho}»",
            Musica = new MusicaStoryboard { Pista = s.MusicaPropia ? "propia" : perfil.Musica, Volumen = 0.4m },
            Escenas = escenas,
            Cta = new LlamadoAccion
            {
                Canal = canal,
                Texto = (s.Identidad ?? new()).TextoCta(canal),
                TextoSecundario = s.Identidad?.CtaSecundario ?? "",
            },
        };
    }

    /// <summary>
    /// Escena alternativa para regenerar una sola escena: mismo tipo, producto y foto; cambia texto (si hay otra opción neutra),
    /// animaciones, cámara, transición y efectos.
    /// </summary>
    public static EscenaStoryboard Variante(EscenaStoryboard e, StoryboardAnuncio s, ContextoValidacion ctx, int intento)
    {
        var perfil = CatalogoCreativo.PerfilPorId(s.Perfil) ?? CatalogoCreativo.Perfiles[0];
        var i = intento + 1;
        string Rotar(string[] lista, string? actual) { var j = Array.IndexOf(lista, actual); return lista[((j < 0 ? 0 : j) + i) % lista.Length]; }
        var nueva = new EscenaStoryboard
        {
            Id = e.Id, Tipo = e.Tipo, DuracionSeg = e.DuracionSeg, ProductoId = e.ProductoId, FotoId = e.FotoId,
            TextoPrincipal = e.TextoPrincipal, TextoSecundario = e.TextoSecundario,
            AnimacionTexto = Rotar(perfil.AnimacionesTexto, e.AnimacionTexto),
            Entrada = Rotar(perfil.Entradas, e.Entrada), Salida = e.Salida,
            Camara = e.Tipo is "hook" or "llamado" or "cierre_marca" ? "estatica" : Rotar(perfil.Camaras, e.Camara),
            Transicion = Rotar(perfil.Transiciones, e.Transicion),
            Efectos = [Rotar(perfil.Efectos, e.Efectos?.FirstOrDefault())],
            Sonidos = e.Sonidos ?? [],
        };
        switch (e.Tipo)
        {
            case "hook": nueva.TextoPrincipal = Rotar(Ganchos.SelectMany(x => x).ToArray(), e.TextoPrincipal); break;
            case "llamado": nueva.TextoPrincipal = Rotar(Llamados, e.TextoPrincipal); break;
            case "precio": nueva.TextoPrincipal = Rotar(Precios, e.TextoPrincipal); break;
            case "exhibicion" or "detalle" when e.ProductoId is not null && ctx.Productos.TryGetValue(e.ProductoId, out var p) && p.FotoIds.Count > 1:
                nueva.FotoId = p.FotoIds.Where(f => f != e.FotoId).OrderBy(f => f).First(); break;
        }
        // Sin cortes abruptos: la escena regenerada no puede sumar un corte seco de más ni cortar hacia el cierre.
        if (nueva.Transicion == "corte" && s.Escenas is { } todas)
        {
            var pos = todas.FindIndex(x => x.Id == e.Id);
            var antesDelCierre = pos >= 0 && pos + 1 < todas.Count && todas[pos + 1].Tipo == "cierre_marca";
            var otros = todas.Take(Math.Max(0, todas.Count - 1)).Count(x => x.Id != e.Id && x.Transicion == "corte");
            if (antesDelCierre || otros >= CatalogoCreativo.MaxCortesSecos) nueva.Transicion = Suave(perfil);
        }
        return nueva;
    }

    /// <summary>Transición del perfil que no es corte seco (la entrada al cierre y los cortes que pasan del máximo).</summary>
    private static string Suave(PerfilCreativo perfil) => perfil.Transiciones.FirstOrDefault(x => x != "corte") ?? "fundido";

    /// <summary>Como máximo <see cref="CatalogoCreativo.MaxCortesSecos"/> cortes secos y ninguno hacia el cierre de marca.</summary>
    private static void SinCortesAbruptos(List<EscenaStoryboard> escenas, PerfilCreativo perfil)
    {
        var cortes = 0;
        for (var i = 0; i < escenas.Count - 1; i++)
        {
            if (escenas[i].Transicion != "corte") continue;
            if (i == escenas.Count - 2 || ++cortes > CatalogoCreativo.MaxCortesSecos) escenas[i].Transicion = Suave(perfil);
        }
    }

    /// <summary>Primera frase de la descripción si es corta y no lleva símbolos; si no, la categoría real.</summary>
    private static string? FraseDetalle(ProductoContexto p)
    {
        var frase = (p.Descripcion ?? "").Split(new[] { '.', '\n', ';', '!', '?' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(frase) && frase.Length is >= 6 and <= 40 && frase.All(c => char.IsLetterOrDigit(c) || c is ' ' or ',' or '-' or '\''))
            return char.ToUpper(frase[0]) + frase[1..];
        return string.IsNullOrWhiteSpace(p.Categoria) || p.Categoria == CatalogoVideo.SinCategoria ? null : Recortar(p.Categoria, 40);
    }

    /// <summary>Recorta en un límite de palabra (sin inventar texto).</summary>
    public static string Recortar(string? texto, int max)
    {
        var t = ValidadorStoryboard.Limpiar(texto);
        if (t.Length <= max) return t;
        var corte = t.LastIndexOf(' ', max);
        return (corte > max / 2 ? t[..corte] : t[..max]).TrimEnd(',', '-', ' ');
    }

    /// <summary>Estira o encoge exhibición y detalle (dentro de sus límites) para acercarse a la duración pedida.</summary>
    private static void AjustarDuracion(List<EscenaStoryboard> escenas, decimal objetivo)
    {
        decimal Total() => escenas.Sum(e => e.DuracionSeg) - escenas.Take(escenas.Count - 1).Sum(e => CatalogoCreativo.TransicionPorId(e.Transicion)?.DuracionSeg ?? 0);
        var flexibles = escenas.Where(e => e.Tipo is "exhibicion" or "detalle" or "precio").ToList();
        for (var paso = 0; paso < 60 && flexibles.Count > 0; paso++)
        {
            var dif = objetivo - Total();
            if (Math.Abs(dif) < 0.15m) break;
            var delta = dif > 0 ? 0.1m : -0.1m;
            var cambio = false;
            foreach (var e in flexibles)
            {
                var t = CatalogoCreativo.TipoEscenaPorId(e.Tipo)!;
                var nueva = e.DuracionSeg + delta;
                if (nueva >= t.DuracionMin && nueva <= t.DuracionMax) { e.DuracionSeg = nueva; cambio = true; }
            }
            if (!cambio) break;
        }
    }
}
