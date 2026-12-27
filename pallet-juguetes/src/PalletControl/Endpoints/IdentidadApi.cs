using PalletControl.Servicios.Videos;
using PalletControl.Servicios.Videos.Identidad;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Endpoints;

/// <summary>
/// Identidad visual de los anuncios: catálogo de opciones (tipografías, paletas, estilos de cierre) y guardado validado.
/// El nombre comercial, el logo y los contactos se siguen editando en la configuración general.
/// </summary>
public static class IdentidadApi
{
    public static void MapIdentidad(this RouteGroupBuilder api)
    {
        api.MapGet("/identidad/catalogo", () => Results.Ok(new
        {
            tipografias = CatalogoCreativo.Tipografias.Select(t => new { t.Id, t.Nombre, t.Finalidad, llamativa = t.Llamativa.Familia, sobria = t.Sobria.Familia, lectura = t.Lectura.Familia }),
            paletas = CatalogoCreativo.Paletas,
            estilosCierre = CatalogoCreativo.EstilosCierre,
            maxTextoCta = CatalogoCreativo.MaxTextoCta,
            maxTextoCtaSecundario = CatalogoCreativo.MaxTextoCtaSecundario,
            contrasteMinimoTexto = ValidadorIdentidad.ContrasteMinimoTexto,
            contrasteRecomendado = ValidadorIdentidad.ContrasteRecomendado,
            predeterminada = new IdentidadVisual(),
        }));

        api.MapGet("/identidad", async (AlmacenVideos alm) =>
        {
            var i = (await alm.ConfiguracionAsync()).Identidad;
            var r = ValidadorIdentidad.Validar(i);
            return Results.Ok(new { identidad = r.Normalizada ?? new IdentidadVisual(), avisos = r.Avisos });
        });

        // Valida sin guardar (para revisar el contraste mientras se eligen colores).
        api.MapPost("/identidad/validar", (IdentidadVisual i) => Results.Ok(ValidadorIdentidad.Validar(i)));

        api.MapPut("/identidad", async (IdentidadVisual i, AlmacenVideos alm) =>
        {
            var r = ValidadorIdentidad.Validar(i);
            if (!r.Valido)
                return Results.BadRequest(new { mensaje = string.Join(" ", r.Errores.Select(e => e.Mensaje)), errores = r.Errores, avisos = r.Avisos });
            await alm.ModificarConfiguracionAsync(c => c.Identidad = r.Normalizada!);
            return Results.Ok(new { identidad = r.Normalizada, avisos = r.Avisos });
        });
    }
}
