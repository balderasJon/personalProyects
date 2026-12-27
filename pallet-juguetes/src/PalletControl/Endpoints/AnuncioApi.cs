using Microsoft.AspNetCore.StaticFiles;
using PalletControl.Servicios.Videos;
using System.Security.Claims;
using PalletControl.Servicios;
using PalletControl.Servicios.Videos.Anuncio;
using PalletControl.Servicios.Videos.Calidad;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Endpoints;

public record VistaAnuncioIn(List<string>? Productos, StoryboardAnuncio? Storyboard, string? Formato, bool VistaPrevia = false);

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

        // Valida el storyboard editado y devuelve las props para el reproductor (URLs del navegador, con la sesión actual)
        // y la revisión de calidad previa a exportar (Fase 7).
        api.MapPost("/anuncios/vista", async (VistaAnuncioIn i, CatalogoVideo cat, AlmacenVideos alm, FotosVideo fotos, CancellationToken ct) =>
        {
            var (p, error) = await PrepararAsync(i, cat, alm, fotos, ct);
            if (error is not null) return error;
            if (!p!.Validacion.Valido) return Results.Ok(new { valido = false, errores = p.Validacion.Errores, p.Avisos, storyboard = (object?)null, props = (object?)null, calidad = (object?)null });

            var logo = p.RutaLogo is not null ? "/api/videos/logo?v=" + Uri.EscapeDataString(p.Cfg.Logo!) : null;
            var musica = p.RutaMusica is not null ? "/api/videos/musica?v=" + Uri.EscapeDataString(p.Cfg.MusicaArchivo!) : null;
            var props = ArmadorAnuncio.Crear(p.Validacion.Normalizado!, p.Productos, p.Cfg, p.Formato,
                f => "/imagenes/" + Uri.EscapeDataString(f.Archivo), logo, musica);
            return Results.Ok(new { valido = true, errores = p.Validacion.Errores, p.Avisos, storyboard = p.Validacion.Normalizado, props, p.Calidad });
        });

        // Exporta el anuncio a MP4 (o a una vista previa en video a media resolución) con la composición «Anuncio».
        // Solo se encola si pasa la validación del storyboard y la revisión de calidad; el archivo terminado se verifica.
        api.MapPost("/anuncios/generar", async (VistaAnuncioIn i, CatalogoVideo cat, AlmacenVideos alm, FotosVideo fotos, RenderizadorVideos rend,
            ClaimsPrincipal user, CancellationToken ct) =>
        {
            var faltan = rend.Requisitos();
            if (faltan.Count > 0) return Results.Json(new Error(string.Join(" ", faltan)), statusCode: 503);
            var (p, error) = await PrepararAsync(i, cat, alm, fotos, ct);
            if (error is not null) return error;
            if (!p!.Validacion.Valido)
                return Results.BadRequest(new { mensaje = "Corrige el anuncio antes de exportarlo: " + p.Validacion.Errores[0].Mensaje, errores = p.Validacion.Errores, p.Calidad });
            if (!p.Calidad!.Apto)
                return Results.BadRequest(new { mensaje = "El anuncio no pasa la revisión de calidad: " + string.Join(" ", p.Calidad.Revisiones.Where(x => x.Estado == ValidadorCalidad.Falla).SelectMany(x => x.Problemas)), p.Calidad });

            var sb = p.Validacion.Normalizado!;
            var medios = rend.NuevosMedios();
            var logo = p.RutaLogo is not null ? RenderizadorVideos.UrlMedio(medios, "marca", p.Cfg.Logo!, p.RutaLogo) : null;
            var musica = p.RutaMusica is not null ? RenderizadorVideos.UrlMedio(medios, "audio", p.Cfg.MusicaArchivo!, p.RutaMusica) : null;
            var props = ArmadorAnuncio.Crear(sb, p.Productos, p.Cfg, p.Formato,
                f => fotos.Ruta(f.Archivo) is { } r ? RenderizadorVideos.UrlMedio(medios, "imagenes", f.Archivo, r) : null, logo, musica);
            var reg = new RegistroVideo
            {
                Id = Inventario.NuevoId(),
                Usuario = user.Identity?.Name ?? "",
                Modalidad = Modalidades.Anuncio,
                Titulo = sb.Titulo,
                Formato = p.Formato.Id,
                VistaPrevia = i.VistaPrevia,
                DuracionSeg = props.Storyboard.DuracionSeg, // ya alineada al ritmo de la música
                Productos = props.Productos.Select(x => new ProductoRegistro(x.Id, x.Nombre, x.Precio)).ToList(),
                Calidad = [.. p.Calidad.Revisiones],
            };
            await rend.EncolarAsync(reg, props, "Anuncio", medios);
            return Results.Accepted($"/api/videos/trabajos/{reg.Id}", new { reg.Id, p.Calidad });
        });

        // Música propia para la vista previa del editor (el render la recibe por URL temporal).
        api.MapGet("/musica", async (AlmacenVideos alm) =>
            AlmacenVideos.Archivo(alm.Audio, (await alm.ConfiguracionAsync()).MusicaArchivo) is { } r
                ? Results.File(r, Tipos.TryGetContentType(r, out var t) ? t : "application/octet-stream", enableRangeProcessing: true)
                : Results.NotFound());
    }

    private record Preparado(ConfiguracionVideo Cfg, FormatoVideo Formato, ResultadoValidacion Validacion, List<ProblemaStoryboard> Avisos,
        List<ProductoVideo> Productos, string? RutaLogo, string? RutaMusica, ReporteCalidad? Calidad);

    /// <summary>Valida el storyboard con los productos reales y, si es válido, hace la revisión de calidad.</summary>
    private static async Task<(Preparado?, IResult?)> PrepararAsync(VistaAnuncioIn i, CatalogoVideo cat, AlmacenVideos alm, FotosVideo fotos, CancellationToken ct)
    {
        if (i.Storyboard is null) return (null, Results.BadRequest(new Error("Falta el storyboard.")));
        var formato = FormatosVideo.Buscar(i.Formato ?? "instagram_reels");
        if (formato is null) return (null, Results.BadRequest(new Error("Formato no válido.")));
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
        var productos = ids.Where(porId.ContainsKey).Select(x => porId[x]).ToList();
        var rutaLogo = AlmacenVideos.Archivo(alm.Marca, cfg.Logo);
        var rutaMusica = cfg.Musica ? AlmacenVideos.Archivo(alm.Audio, cfg.MusicaArchivo) : null;
        var calidad = r.Valido ? ValidadorCalidad.Revisar(r.Normalizado!, productos.ToDictionary(p => p.Id), cfg, fotos.Ruta, rutaLogo, rutaMusica) : null;
        return (new Preparado(cfg, formato, r, avisos, productos, rutaLogo, rutaMusica, calidad), null);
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
