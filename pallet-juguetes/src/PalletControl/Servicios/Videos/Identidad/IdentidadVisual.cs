using System.Globalization;
using System.Text.RegularExpressions;
using PalletControl.Servicios.Videos.Storyboard;

namespace PalletControl.Servicios.Videos.Identidad;

/// <summary>
/// Identidad visual de los anuncios: colores, tipografía, estilo de cierre, logo en escenas y textos del llamado a la acción.
/// Se guarda dentro de <see cref="ConfiguracionVideo"/> (datos/videos/configuracion.json); el nombre comercial, el logo y los
/// contactos siguen en la configuración general (los usa también el video carrusel). Ningún valor de marca va fijo en el código.
/// </summary>
public class IdentidadVisual
{
    public ColoresIdentidad Colores { get; set; } = new();
    public string Tipografia { get; set; } = "jugueton";
    public string EstiloCierre { get; set; } = "logo_contactos";
    /// <summary>Mostrar el logo pequeño en una esquina de las escenas (no en el gancho ni en el cierre).</summary>
    public bool LogoEnEscenas { get; set; }
    public string CtaWhatsApp { get; set; } = TextosPredeterminados.WhatsApp;
    public string CtaTelefono { get; set; } = TextosPredeterminados.Telefono;
    public string CtaMensaje { get; set; } = TextosPredeterminados.Mensaje;
    /// <summary>Segundo renglón del llamado (opcional), p. ej. «Entregas en Monterrey» si es cierto para el negocio.</summary>
    public string CtaSecundario { get; set; } = "";

    /// <summary>Texto del llamado para un canal.</summary>
    public string TextoCta(string canal) => canal switch
    {
        "whatsapp" => CtaWhatsApp,
        "telefono" => CtaTelefono,
        _ => CtaMensaje,
    };
}

public class ColoresIdentidad
{
    public string Fondo { get; set; } = "#06102E";
    public string Primario { get; set; } = "#16307A";
    public string Secundario { get; set; } = "#E63946";
    public string Acento { get; set; } = "#FFD60A";
    public string Texto { get; set; } = "#FFFFFF";
}

public static class TextosPredeterminados
{
    public const string WhatsApp = "Escríbenos por WhatsApp";
    public const string Telefono = "Llámanos";
    public const string Mensaje = "Envíanos un mensaje";
}

public record ProblemaIdentidad(string Campo, string Mensaje);

public record ResultadoIdentidad(bool Valido, IReadOnlyList<ProblemaIdentidad> Errores, IReadOnlyList<ProblemaIdentidad> Avisos, IdentidadVisual? Normalizada);

/// <summary>Valida y normaliza la identidad visual que captura el usuario.</summary>
public static class ValidadorIdentidad
{
    private static readonly Regex Hex = new("^#[0-9a-fA-F]{6}$", RegexOptions.Compiled);

    /// <summary>Contraste mínimo del texto sobre el fondo (WCAG 2.x, nivel AA para texto normal).</summary>
    public const double ContrasteMinimoTexto = 4.5;
    /// <summary>Contraste recomendado para elementos grandes (paneles, precio, botón): WCAG AA para texto grande.</summary>
    public const double ContrasteRecomendado = 3.0;

    public static ResultadoIdentidad Validar(IdentidadVisual? entrada)
    {
        var errores = new List<ProblemaIdentidad>();
        var avisos = new List<ProblemaIdentidad>();
        void E(string c, string m) => errores.Add(new(c, m));
        void A(string c, string m) => avisos.Add(new(c, m));
        if (entrada is null) { E("identidad", "Falta la identidad visual."); return new(false, errores, avisos, null); }

        var i = new IdentidadVisual();
        var c = entrada.Colores ?? new ColoresIdentidad();
        string Color(string? v, string campo, string nombre)
        {
            var x = (v ?? "").Trim();
            if (Hex.IsMatch(x)) return x.ToUpperInvariant();
            E("colores." + campo, $"El color {nombre} debe tener el formato #RRGGBB.");
            return "#000000";
        }
        i.Colores = new ColoresIdentidad
        {
            Fondo = Color(c.Fondo, "fondo", "de fondo"),
            Primario = Color(c.Primario, "primario", "principal"),
            Secundario = Color(c.Secundario, "secundario", "secundario"),
            Acento = Color(c.Acento, "acento", "de acento"),
            Texto = Color(c.Texto, "texto", "del texto"),
        };
        if (errores.Count == 0)
        {
            var k = i.Colores;
            var tf = Contraste(k.Texto, k.Fondo);
            if (tf < ContrasteMinimoTexto)
                E("colores.texto", $"El texto no se leería sobre el fondo: contraste {tf:0.0}:1 (mínimo {ContrasteMinimoTexto}:1). Aclara u oscurece uno de los dos.");
            var tp = Contraste(k.Texto, k.Primario);
            if (tp < ContrasteRecomendado)
                A("colores.primario", $"Los textos sobre los paneles del color principal tendrían poco contraste ({tp:0.0}:1; se recomienda {ContrasteRecomendado}:1 o más).");
            var af = Contraste(k.Acento, k.Fondo);
            if (af < ContrasteRecomendado)
                A("colores.acento", $"El color de acento (precio, botón) se distinguiría poco del fondo ({af:0.0}:1; se recomienda {ContrasteRecomendado}:1 o más).");
        }

        i.Tipografia = CatalogoCreativo.TipografiaPorId(entrada.Tipografia) is { } t ? t.Id : Invalido("tipografia", "Tipografía", entrada.Tipografia, "jugueton");
        i.EstiloCierre = CatalogoCreativo.EstilosCierre.Any(x => x.Id == entrada.EstiloCierre) ? entrada.EstiloCierre : Invalido("estiloCierre", "Estilo de cierre", entrada.EstiloCierre, "logo_contactos");
        i.LogoEnEscenas = entrada.LogoEnEscenas;

        i.CtaWhatsApp = Cta(entrada.CtaWhatsApp, "ctaWhatsApp", TextosPredeterminados.WhatsApp, CatalogoCreativo.MaxTextoCta);
        i.CtaTelefono = Cta(entrada.CtaTelefono, "ctaTelefono", TextosPredeterminados.Telefono, CatalogoCreativo.MaxTextoCta);
        i.CtaMensaje = Cta(entrada.CtaMensaje, "ctaMensaje", TextosPredeterminados.Mensaje, CatalogoCreativo.MaxTextoCta);
        i.CtaSecundario = Cta(entrada.CtaSecundario, "ctaSecundario", "", CatalogoCreativo.MaxTextoCtaSecundario);

        return new(errores.Count == 0, errores, avisos, errores.Count == 0 ? i : null);

        string Invalido(string campo, string nombre, string? valor, string predeterminado)
        {
            E(campo, $"{nombre} no válido: «{valor}».");
            return predeterminado;
        }

        // Mismas reglas que los textos del anuncio (sin marcado, sin números ni afirmaciones comerciales); vacío = predeterminado.
        string Cta(string? valor, string campo, string predeterminado, int max)
        {
            var v = ValidadorStoryboard.Limpiar(valor);
            if (v.Length == 0) return predeterminado;
            foreach (var m in ValidadorStoryboard.RevisarTextoLibre(v, max)) E(campo, m);
            return v;
        }
    }

    /// <summary>Razón de contraste WCAG 2.x entre dos colores #RRGGBB (1 a 21).</summary>
    public static double Contraste(string a, string b)
    {
        double L(string hex)
        {
            double Canal(int i)
            {
                var v = int.Parse(hex.AsSpan(1 + i * 2, 2), NumberStyles.HexNumber) / 255.0;
                return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Canal(0) + 0.7152 * Canal(1) + 0.0722 * Canal(2);
        }
        var (x, y) = (L(a), L(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }
}
