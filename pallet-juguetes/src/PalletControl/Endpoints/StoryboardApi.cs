using PalletControl.Servicios.Videos;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Endpoints;

public record ValidarStoryboardIn(List<string>? Productos, StoryboardAnuncio? Storyboard);

/// <summary>
/// Contrato del storyboard de anuncios: catálogo controlado, esquema JSON y validación contra los datos reales de la BD.
/// Solo lectura: no modifica productos, precios ni la configuración.
/// </summary>
public static class StoryboardApi
{
    public static void MapStoryboard(this RouteGroupBuilder api)
    {
        api.MapGet("/storyboard/catalogo", () => Results.Ok(CatalogoCreativo.Exportar()));

        api.MapGet("/storyboard/esquema", () => Results.Text(EsquemaStoryboard.Generar().ToJsonString(), "application/schema+json"));

        api.MapPost("/storyboard/validar", async (ValidarStoryboardIn i, CatalogoVideo cat, AlmacenVideos alm, CancellationToken ct) =>
        {
            var ids = i.Productos ?? i.Storyboard?.Escenas?.Where(e => e?.ProductoId is not null).Select(e => e.ProductoId!).Distinct().ToList() ?? [];
            if (ids.Count == 0) return Results.BadRequest(new Error("Indica los productos del anuncio."));
            var (ctx, noAptos) = await ContextoStoryboard.CrearAsync(cat, await alm.ConfiguracionAsync(), ids, ct);
            if (noAptos.Count > 0)
                return Results.BadRequest(new Error($"{noAptos.Count} producto(s) no existen o no son aptos para video (sin foto válida, sin precio, retirados o agotados)."));
            var r = ValidadorStoryboard.Validar(i.Storyboard, ctx);
            return Results.Ok(new { valido = r.Valido, errores = r.Errores, avisos = r.Avisos, storyboard = r.Normalizado });
        });
    }
}
