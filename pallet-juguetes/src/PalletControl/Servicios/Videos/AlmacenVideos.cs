using System.Text.Json;

namespace PalletControl.Servicios.Videos;

/// <summary>
/// Archivos propios del módulo de videos, en datos/videos (fuera del esquema de la BD):
///   configuracion.json · historial.json · marca/ (logotipo) · audio/ (música propia) · salidas/ (MP4) · previas/ · registros/ (bitácora de cada render).
/// </summary>
public class AlmacenVideos
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly SemaphoreSlim candado = new(1, 1);
    private ConfiguracionVideo? config;
    private List<RegistroVideo>? historial;

    public string Carpeta { get; }
    public string Marca => Sub("marca");
    public string Audio => Sub("audio");
    public string Salidas => Sub("salidas");
    public string Previas => Sub("previas");
    public string Registros => Sub("registros");
    public string Trabajo => Sub("trabajo");

    public AlmacenVideos(string carpeta)
    {
        Carpeta = carpeta;
        Directory.CreateDirectory(carpeta);
    }

    private string Sub(string n) { var d = Path.Combine(Carpeta, n); Directory.CreateDirectory(d); return d; }

    /// <summary>Ruta de un archivo simple (sin carpetas) dentro de una subcarpeta del módulo; null si no es seguro o no existe.</summary>
    public static string? Archivo(string carpeta, string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre != Path.GetFileName(nombre) || nombre.Contains("..")) return null;
        var ruta = Path.Combine(carpeta, nombre);
        return File.Exists(ruta) ? ruta : null;
    }

    // ---------------- Configuración ----------------

    public async Task<ConfiguracionVideo> ConfiguracionAsync()
    {
        await candado.WaitAsync();
        try { return Clonar(config ??= Leer<ConfiguracionVideo>("configuracion.json") ?? new ConfiguracionVideo()); }
        finally { candado.Release(); }
    }

    public async Task<ConfiguracionVideo> ModificarConfiguracionAsync(Action<ConfiguracionVideo> cambio)
    {
        await candado.WaitAsync();
        try
        {
            var c = Clonar(config ??= Leer<ConfiguracionVideo>("configuracion.json") ?? new ConfiguracionVideo());
            cambio(c);
            Escribir("configuracion.json", c);
            config = c;
            return Clonar(c);
        }
        finally { candado.Release(); }
    }

    // ---------------- Historial ----------------

    public async Task<List<RegistroVideo>> HistorialAsync()
    {
        await candado.WaitAsync();
        try { return (historial ??= Leer<List<RegistroVideo>>("historial.json") ?? []).Select(Clonar).ToList(); }
        finally { candado.Release(); }
    }

    public async Task GuardarRegistroAsync(RegistroVideo r)
    {
        await candado.WaitAsync();
        try
        {
            historial ??= Leer<List<RegistroVideo>>("historial.json") ?? [];
            historial.RemoveAll(x => x.Id == r.Id);
            historial.Insert(0, Clonar(r));
            Escribir("historial.json", historial);
        }
        finally { candado.Release(); }
    }

    public async Task<bool> BorrarRegistroAsync(string id)
    {
        await candado.WaitAsync();
        try
        {
            historial ??= Leer<List<RegistroVideo>>("historial.json") ?? [];
            var r = historial.FirstOrDefault(x => x.Id == id);
            if (r is null) return false;
            if (Archivo(Salidas, r.Archivo) is { } ruta) File.Delete(ruta);
            historial.Remove(r);
            Escribir("historial.json", historial);
            return true;
        }
        finally { candado.Release(); }
    }

    // ---------------- utilidades ----------------

    private T? Leer<T>(string nombre)
    {
        var ruta = Path.Combine(Carpeta, nombre);
        if (!File.Exists(ruta)) return default;
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(ruta), Json); }
        catch (JsonException)
        {
            // Archivo dañado: se conserva una copia y se empieza de nuevo.
            File.Copy(ruta, ruta + ".danado-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true);
            return default;
        }
    }

    private void Escribir<T>(string nombre, T valor)
    {
        var ruta = Path.Combine(Carpeta, nombre);
        var tmp = ruta + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(valor, Json));
        File.Move(tmp, ruta, true);
    }

    private static T Clonar<T>(T v) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, Json), Json)!;
}
