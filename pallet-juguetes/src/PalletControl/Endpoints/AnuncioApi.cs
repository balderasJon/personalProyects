using Microsoft.AspNetCore.StaticFiles;
using PalletControl.Servicios.Videos;
using PalletControl.Servicios.Videos.Anuncio;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Endpoints;

public record VistaAnuncioIn(List<string>? Productos, StoryboardAnuncio? Storyboard, string? Formato);

/// <summary>
/// Editor de anuncios con vista previa en el navegador (Fase 6): valida el storyboard editado, arma las props con los
/// datos reales (precio, fotos, identidad) y entrega los archivos del reproductor. No renderiza ni modifica la BD.
/// </summary>
public static class AnuncioApi
{
    private static readonly FileExtensionContentTypeProvider Tipos = new();

    public static void MapAnuncio(this RouteGroupBuilder api)
    {
        // ¿Está construido el reproductor? (npm install en video-promos lo construye)
        api.MapGet("/editor/estado", (RenderizadorVideos rend) =>
        {
            var js = Archivo(Reproductor(rend), "reproductor.js");
            return Results.Ok(new
            {
                listo = js is not null,
                version = js is null ? null : File.GetLastWriteTimeUtc(js).Ticks.ToString(),
                mensaje = js is not null ? null
                    : rend.Proyecto() is null
                        ? "No se encontró la carpeta del generador (video-promos)."
                        : "Falta construir el reproductor: en la carpeta video-promos ejecuta «npm install» (o «npm run reproductor»).",
            });
        });

        // Archivos del reproductor (JS, CSS, fuentes) y de public/ (audio generado). Solo dentro de esas carpetas.
        api.MapGet("/editor/archivo/{**ruta}", (string ruta, RenderizadorVideos rend) => Servir(Reproductor(rend), ruta));
        api.MapGet("/editor/public/{**ruta}", (string ruta, RenderizadorVideos rend) =>
            Servir(rend.Proyecto() is { } p ? Path.Combine(p, "public") : null, ruta));

        // Valida el storyboard editado y devuelve las props para el reproductor (URLs del navegador, con la sesión actual).
        api.MapPost("/anuncios/vista", async (VistaAnuncioIn i, CatalogoVideo cat, AlmacenVideos alm, CancellationToken ct) =>
        {
            if (i.Storyboard is null) return Results.BadRequest(new Error("Falta el storyboard."));
            var formato = FormatosVideo.Buscar(i.Formato ?? "instagram_reels");
            if (formato is null) return Results.BadRequest(new Error("Formato no válido."));
            var cfg = await alm.ConfiguracionAsync();
            var ids = (i.Productos is { Count: > 0 } l ? l : i.Storyboard.Escenas?.Where(e => e?.ProductoId is not null).Select(e => e.ProductoId!).ToList() ?? [])
                .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            var todos = await cat.ConsultarAsync(cfg, ct);
            var porId = todos.ToDictionary(p => p.Id);
            var (ctx, noAptos) = await ContextoStoryboard.CrearAsync(todos, cfg, ids);
            var r = ValidadorStoryboard.Validar(i.Storyboard, ctx);
            var avisos = r.Avisos.ToList();
            if (noAptos.Count > 0)
                avisos.Insert(0, new ProblemaStoryboard("productos", $"{noAptos.Count} juguete(s) ya no son aptos para video (sin foto, sin precio, retirados o agotados)."));
            if (!r.Valido) return Results.Ok(new { valido = false, errores = r.Errores, avisos, storyboard = (object?)null, props = (object?)null });

            var logo = AlmacenVideos.Archivo(alm.Marca, cfg.Logo) is not null ? "/api/videos/logo?v=" + Uri.EscapeDataString(cfg.Logo!) : null;
            var musica = AlmacenVideos.Archivo(alm.Audio, cfg.MusicaArchivo) is not null ? "/api/videos/musica?v=" + Uri.EscapeDataString(cfg.MusicaArchivo!) : null;
            var props = ArmadorAnuncio.Crear(r.Normalizado!, ids.Where(porId.ContainsKey).Select(x => porId[x]), cfg, formato,
                f => "/imagenes/" + Uri.EscapeDataString(f.Archivo), logo, musica);
            return Results.Ok(new { valido = true, errores = r.Errores, avisos, storyboard = r.Normalizado, props });
        });

        // Música propia para la vista previa del editor (el render la recibe por URL temporal).
        api.MapGet("/musica", async (AlmacenVideos alm) =>
            AlmacenVideos.Archivo(alm.Audio, (await alm.ConfiguracionAsync()).MusicaArchivo) is { } r
                ? Results.File(r, Tipos.TryGetContentType(r, out var t) ? t : "application/octet-stream", enableRangeProcessing: true)
                : Results.NotFound());
    }

    private static string? Reproductor(RenderizadorVideos rend) => rend.Proyecto() is { } p ? Path.Combine(p, "dist", "reproductor") : null;

    /// <summary>Ruta física de un archivo dentro de una carpeta base (rechaza «..», rutas absolutas y enlaces fuera de la carpeta).</summary>
    public static string? Archivo(string? baseDir, string ruta)
    {
        if (baseDir is null || string.IsNullOrWhiteSpace(ruta) || ruta.Contains("..") || Path.IsPathRooted(ruta)) return null;
        var raiz = Path.GetFullPath(baseDir) + Path.DirectorySeparatorChar;
        var completa = Path.GetFullPath(Path.Combine(raiz, ruta));
        return completa.StartsWith(raiz, StringComparison.Ordinal) && File.Exists(completa) ? completa : null;
    }

    private static IResult Servir(string? baseDir, string ruta) =>
        Archivo(baseDir, ruta) is { } f
            ? Results.File(f, Tipos.TryGetContentType(f, out var t) ? t : "application/octet-stream", enableRangeProcessing: true)
            : Results.NotFound();
}
