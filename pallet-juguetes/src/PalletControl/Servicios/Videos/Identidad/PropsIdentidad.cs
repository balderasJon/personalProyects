namespace PalletControl.Servicios.Videos.Identidad;

/// <summary>Identidad tal como la recibe la composición «Anuncio» de Remotion (propiedad <c>identidad</c> de PropsAnuncio).</summary>
public record IdentidadAnuncio(
    string Nombre, string? LogoUrl, ColoresIdentidad Colores, string Tipografia, string EstiloCierre, bool LogoEnEscenas, ContactoAnuncio Contacto);

public record ContactoAnuncio(string Telefono, string WhatsApp, string Facebook, string Instagram, string TikTok);

public static class PropsIdentidad
{
    /// <summary>
    /// Arma la identidad para el render a partir de la configuración guardada. El logo llega como URL temporal del render
    /// (o null). Si la identidad guardada no pasa la validación (archivo editado a mano), se usan los valores predeterminados.
    /// </summary>
    public static IdentidadAnuncio Crear(ConfiguracionVideo cfg, string? logoUrl)
    {
        var identidad = ValidadorIdentidad.Validar(cfg.Identidad).Normalizada ?? new IdentidadVisual();
        return new IdentidadAnuncio(
            cfg.NombreComercial, logoUrl, identidad.Colores, identidad.Tipografia, identidad.EstiloCierre,
            identidad.LogoEnEscenas && logoUrl is not null,
            new ContactoAnuncio(cfg.Telefono, cfg.WhatsApp, cfg.Facebook, cfg.Instagram, cfg.TikTok));
    }
}
