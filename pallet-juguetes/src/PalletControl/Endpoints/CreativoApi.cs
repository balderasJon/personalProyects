using PalletControl.Servicios;
using PalletControl.Servicios.Videos;
using PalletControl.Servicios.Videos.Creativo;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Endpoints;

public record PropuestasIn(List<string>? Productos, string? Perfil, string? TipoAnuncio, decimal? DuracionSeg);
public record RegenerarEscenaIn(List<string>? Productos, StoryboardAnuncio? Storyboard, string? EscenaId, string? Indicacion);

/// <summary>
/// Motor creativo de anuncios: estado (si Claude está configurado), 3 propuestas por solicitud y regeneración de una escena.
/// Solo lectura sobre la BD: no modifica productos, precios ni configuración.
/// </summary>
public static class CreativoApi
{
    public static void MapCreativo(this RouteGroupBuilder api)
    {
        api.MapGet("/creativo/estado", (IModeloCreativo m) => Results.Ok(new
        {
            claude = m.Disponible,
            modelo = m.Disponible ? m.Modelo : null,
            mensaje = m.Disponible
                ? "Las propuestas se generan con Claude y se validan antes de usarse."
                : "Claude no está configurado: las propuestas se generan con reglas. Para usar Claude configura la clave en este equipo (ver README).",
        }));

        api.MapPost("/creativo/propuestas", async (PropuestasIn i, CatalogoVideo cat, AlmacenVideos alm, MotorCreativo motor, CancellationToken ct) =>
        {
            var ids = (i.Productos ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            if (ids.Count == 0) return Results.BadRequest(new Error("Elige al menos un juguete."));
            if (ids.Count > 5) return Results.BadRequest(new Error("Un anuncio puede mostrar hasta 5 juguetes."));
            var perfil = i.Perfil ?? "explosivo";
            if (CatalogoCreativo.PerfilPorId(perfil) is null) return Results.BadRequest(new Error("Perfil creativo no válido."));
            var tipo = i.TipoAnuncio ?? (ids.Count > 1 ? "carrusel" : "producto_individual");
            if (tipo is not ("carrusel" or "producto_individual")) return Results.BadRequest(new Error("Tipo de anuncio no válido."));
            if (tipo == "carrusel" && ids.Count < 2) return Results.BadRequest(new Error("Un carrusel necesita al menos 2 juguetes."));
            if (tipo == "producto_individual" && ids.Count > 1) return Results.BadRequest(new Error("Un anuncio individual muestra un solo juguete."));
            var duracion = i.DuracionSeg ?? 15m;
            if (duracion < CatalogoCreativo.DuracionMinTotal || duracion > CatalogoCreativo.DuracionMaxTotal)
                return Results.BadRequest(new Error($"La duración debe estar entre {CatalogoCreativo.DuracionMinTotal} y {CatalogoCreativo.DuracionMaxTotal} segundos."));

            var cfg = await alm.ConfiguracionAsync();
            var (ctx, noAptos) = await ContextoStoryboard.CrearAsync(cat, cfg, ids, ct);
            if (noAptos.Count > 0)
                return Results.BadRequest(new Error($"{noAptos.Count} juguete(s) no son aptos para video (sin foto válida, sin precio, retirados o agotados)."));
            try
            {
                var musicaPropia = cfg.Musica && !string.IsNullOrWhiteSpace(cfg.MusicaArchivo);
                var r = await motor.PropuestasAsync(new SolicitudCreativa(ids, perfil, tipo, duracion, musicaPropia, cfg.Identidad), ctx, ct);
                return Results.Ok(new { fuente = r.Fuente, modelo = r.Modelo, avisos = r.Avisos,
                    propuestas = r.Propuestas.Select(p => new { fuente = p.Fuente, storyboard = p.Storyboard, avisos = p.Avisos }) });
            }
            catch (ErrorNegocio e) { return Results.Json(new Error(e.Message), statusCode: e.Estado); }
        });

        api.MapPost("/creativo/regenerar-escena", async (RegenerarEscenaIn i, CatalogoVideo cat, AlmacenVideos alm, MotorCreativo motor, CancellationToken ct) =>
        {
            if (i.Storyboard is null || string.IsNullOrWhiteSpace(i.EscenaId)) return Results.BadRequest(new Error("Indica el storyboard y la escena."));
            var ids = i.Productos ?? i.Storyboard.Escenas?.Where(e => e?.ProductoId is not null).Select(e => e.ProductoId!).Distinct().ToList() ?? [];
            if (ids.Count == 0) return Results.BadRequest(new Error("Indica los juguetes del anuncio."));
            var (ctx, noAptos) = await ContextoStoryboard.CrearAsync(cat, await alm.ConfiguracionAsync(), ids, ct);
            if (noAptos.Count > 0) return Results.BadRequest(new Error($"{noAptos.Count} juguete(s) ya no son aptos para video."));
            try
            {
                var r = await motor.RegenerarEscenaAsync(i.Storyboard, i.EscenaId, i.Indicacion, ctx, ct);
                return Results.Ok(new { fuente = r.Fuente, storyboard = r.Storyboard, avisos = r.Avisos });
            }
            catch (ErrorNegocio e) { return Results.Json(new Error(e.Message), statusCode: e.Estado); }
        });
    }
}
