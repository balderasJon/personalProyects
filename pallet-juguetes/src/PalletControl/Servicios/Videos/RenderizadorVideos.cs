using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace PalletControl.Servicios.Videos;

/// <summary>Lo que recibe la composición de Remotion. Solo datos ya validados; nunca credenciales ni rutas de la BD.</summary>
public record PropsVideo(
    string Formato, int ZonaSuperior, int ZonaInferior, string Modalidad, string? Etiqueta,
    MarcaProps Marca, TextosProps Textos, AudioProps Audio, decimal SegundosPorProducto,
    IReadOnlyList<ProductoProps> Productos);
public record MarcaProps(string Nombre, string Telefono, string WhatsApp, string Facebook, string Instagram, string TikTok, string? LogoUrl);
public record TextosProps(string Intro, string CierreTitulo, string CierreLinea1, string CierreLinea2);
public record AudioProps(bool Musica, string? MusicaUrl, decimal VolumenMusica, bool Efectos);
public record ProductoProps(string Id, string Nombre, string Categoria, decimal Precio, decimal? PrecioAnterior, string? TipoPrecioAnterior, string FotoUrl);

/// <summary>
/// Servicio de renderizado: cola de trabajos (uno a la vez) que ejecuta el proyecto Remotion (video-promos/scripts/render.mjs)
/// con Node.js. Las fotos se entregan al renderizador por /videos-medios/{token}/..., con un token aleatorio que solo vale
/// para los archivos de ese trabajo y mientras se renderiza.
/// </summary>
public class RenderizadorVideos : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Channel<string> cola = Channel.CreateUnbounded<string>();
    private readonly ConcurrentDictionary<string, RegistroVideo> trabajos = new();
    private readonly ConcurrentDictionary<string, (string Token, object Props, string Composicion, Dictionary<string, string> Medios)> pendientes = new();
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> tokens = new();
    private readonly ConcurrentDictionary<string, Process> procesos = new();
    private readonly AlmacenVideos almacen;
    private readonly IConfiguration cfg;
    private readonly IWebHostEnvironment env;
    private readonly IServer servidor;
    private readonly ILogger<RenderizadorVideos> log;

    public RenderizadorVideos(AlmacenVideos almacen, IConfiguration cfg, IWebHostEnvironment env, IServer servidor, ILogger<RenderizadorVideos> log)
    {
        this.almacen = almacen; this.cfg = cfg; this.env = env; this.servidor = servidor; this.log = log;
    }

    // ---------------- Entorno ----------------

    public string? Proyecto()
    {
        var conf = cfg["Videos:Proyecto"];
        var candidatos = new List<string>();
        if (!string.IsNullOrWhiteSpace(conf)) candidatos.Add(Path.IsPathRooted(conf) ? conf : Path.Combine(env.ContentRootPath, conf));
        candidatos.Add(Path.Combine(env.ContentRootPath, "video-promos"));
        candidatos.Add(Path.Combine(env.ContentRootPath, "..", "..", "video-promos"));
        return candidatos.Select(Path.GetFullPath).FirstOrDefault(d => File.Exists(Path.Combine(d, "scripts", "render.mjs")));
    }

    public string? Node()
    {
        var conf = cfg["Videos:Node"];
        if (!string.IsNullOrWhiteSpace(conf)) return File.Exists(conf) ? conf : null;
        var exe = OperatingSystem.IsWindows() ? "node.exe" : "node";
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            try { var r = Path.Combine(dir.Trim('"'), exe); if (File.Exists(r)) return r; } catch (ArgumentException) { }
        }
        // Instalado después de abrir la aplicación (el PATH del proceso aún no lo incluye).
        foreach (var r in new[] { @"C:\Program Files\nodejs\node.exe", "/usr/local/bin/node", "/usr/bin/node", "/opt/homebrew/bin/node" })
            if (File.Exists(r)) return r;
        return null;
    }

    /// <summary>Qué falta para poder renderizar (vacío = listo).</summary>
    public List<string> Requisitos()
    {
        var faltan = new List<string>();
        if (Node() is null) faltan.Add("Node.js no está instalado (https://nodejs.org, versión LTS).");
        var p = Proyecto();
        if (p is null) faltan.Add("No se encontró la carpeta del generador (video-promos). Configúrala en appsettings.json › Videos:Proyecto.");
        else if (!Directory.Exists(Path.Combine(p, "node_modules", "remotion"))) faltan.Add($"Faltan las dependencias del generador: ejecuta «npm install» en {p}.");
        return faltan;
    }

    // ---------------- Medios para el renderizador ----------------

    /// <summary>Ruta física de un medio autorizado para un token vigente, o null.</summary>
    public string? Medio(string token, string tipo, string archivo) =>
        tokens.TryGetValue(token, out var permitidos) && permitidos.TryGetValue(tipo + "/" + archivo, out var ruta) && File.Exists(ruta) ? ruta : null;

    private string BaseUrl()
    {
        var dir = servidor.Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault() ?? "http://127.0.0.1:5080";
        var u = new Uri(dir.Replace("0.0.0.0", "127.0.0.1").Replace("[::]", "127.0.0.1").Replace("+", "127.0.0.1").Replace("*", "127.0.0.1"));
        return $"{u.Scheme}://{(u.Host == "localhost" ? "127.0.0.1" : u.Host)}:{u.Port}";
    }

    // ---------------- Cola ----------------

    public record Medios(Dictionary<string, string> Rutas, string Token, string Base);

    /// <summary>Crea un token y la base de URL para los medios de un trabajo nuevo.</summary>
    public Medios NuevosMedios() => new([], Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(), BaseUrl());

    public static string UrlMedio(Medios m, string tipo, string archivo, string ruta)
    {
        m.Rutas[tipo + "/" + archivo] = ruta;
        return $"{m.Base}/videos-medios/{m.Token}/{tipo}/{Uri.EscapeDataString(archivo)}";
    }

    public async Task<RegistroVideo> EncolarAsync(RegistroVideo reg, object props, string composicion, Medios medios)
    {
        reg.Estado = "en_cola"; reg.Etapa = "En cola";
        trabajos[reg.Id] = reg;
        pendientes[reg.Id] = (medios.Token, props, composicion, medios.Rutas);
        if (!reg.VistaPrevia) await almacen.GuardarRegistroAsync(reg);
        await cola.Writer.WriteAsync(reg.Id);
        log.LogInformation("Video {Id} en cola: {Modalidad}, {Formato}, {N} juguetes{Previa}", reg.Id, reg.Modalidad, reg.Formato, reg.Productos.Count, reg.VistaPrevia ? " (vista previa)" : "");
        return reg;
    }

    public RegistroVideo? Trabajo(string id) => trabajos.TryGetValue(id, out var r) ? r : null;

    public bool Cancelar(string id)
    {
        if (!trabajos.TryGetValue(id, out var r) || r.Estado is "listo" or "error" or "cancelado") return false;
        r.Estado = "cancelado"; r.Etapa = "Cancelado";
        if (procesos.TryGetValue(id, out var p)) try { p.Kill(true); } catch (InvalidOperationException) { }
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await foreach (var id in cola.Reader.ReadAllAsync(stop))
        {
            if (!trabajos.TryGetValue(id, out var reg) || !pendientes.TryRemove(id, out var p)) continue;
            if (reg.Estado == "cancelado") { await GuardarAsync(reg); continue; }
            tokens[p.Token] = p.Medios;
            try { await RenderizarAsync(reg, p.Props, p.Composicion, stop); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogError(e, "Video {Id}: error al renderizar", id);
                reg.Estado = "error"; reg.Error = e.Message; reg.Etapa = "Error";
            }
            finally
            {
                tokens.TryRemove(p.Token, out _);
                reg.TerminadoUtc = DateTime.UtcNow;
                await GuardarAsync(reg);
            }
        }
    }

    private async Task GuardarAsync(RegistroVideo reg)
    {
        if (!reg.VistaPrevia) await almacen.GuardarRegistroAsync(reg);
    }

    private async Task RenderizarAsync(RegistroVideo reg, object props, string composicion, CancellationToken stop)
    {
        var faltan = Requisitos();
        if (faltan.Count > 0) throw new InvalidOperationException(string.Join(" ", faltan));
        var proyecto = Proyecto()!;
        var carpetaSalida = reg.VistaPrevia ? almacen.Previas : almacen.Salidas;
        var archivo = $"{(reg.VistaPrevia ? "previa" : "video")}-{DateTime.Now:yyyyMMdd-HHmmss}-{reg.Formato}-{reg.Id}.mp4";
        var salida = Path.Combine(carpetaSalida, archivo);
        var entrada = Path.Combine(almacen.Trabajo, reg.Id + ".json");
        await File.WriteAllTextAsync(entrada, JsonSerializer.Serialize(new { composicion, props }, Json), stop);
        var bitacora = Path.Combine(almacen.Registros, reg.Id + ".log");

        var psi = new ProcessStartInfo(Node()!)
        {
            WorkingDirectory = proyecto,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add(Path.Combine("scripts", "render.mjs"));
        psi.ArgumentList.Add("--entrada"); psi.ArgumentList.Add(entrada);
        psi.ArgumentList.Add("--salida"); psi.ArgumentList.Add(salida);
        if (reg.VistaPrevia) { psi.ArgumentList.Add("--escala"); psi.ArgumentList.Add("0.5"); }
        // Node recién instalado: su carpeta al PATH para que npx/npm internos funcionen.
        psi.Environment["PATH"] = Path.GetDirectoryName(Node()!) + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");

        reg.Estado = "renderizando"; reg.Etapa = "Preparando"; reg.Progreso = 0;
        await GuardarAsync(reg);
        var inicio = Stopwatch.StartNew();
        await using var log = new StreamWriter(bitacora, append: false) { AutoFlush = true };
        await log.WriteLineAsync($"[{DateTime.Now:O}] {reg.Modalidad} · {reg.Formato} · {reg.Productos.Count} juguetes · composición {composicion}");

        using var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var ultimaLinea = "";
        var errorDeclarado = false; // la línea «ERROR …» de render.mjs es el motivo; el resto de stderr es detalle técnico
        Calidad.VerificacionMp4? verificacion = null;
        void Linea(string? l, bool error)
        {
            if (l is null) return;
            lock (log) log.WriteLine((error ? "ERR " : "    ") + l);
            if (l.StartsWith("PROGRESO ") && decimal.TryParse(l[9..], NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) reg.Progreso = Math.Clamp(v, 0, 1);
            else if (l.StartsWith("ETAPA ")) reg.Etapa = l[6..];
            else if (l.StartsWith("DURACION ") && decimal.TryParse(l[9..], NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) reg.DuracionSeg = d;
            else if (l.StartsWith("VERIFICACION ")) verificacion = Calidad.ValidadorCalidad.LeerVerificacion(l[13..]);
            else if (l.StartsWith("ERROR ")) { ultimaLinea = l[6..].Replace("Error: ", ""); errorDeclarado = true; }
            else if (error && !errorDeclarado && !string.IsNullOrWhiteSpace(l)) ultimaLinea = l;
        }
        proc.OutputDataReceived += (_, e) => Linea(e.Data, false);
        proc.ErrorDataReceived += (_, e) => Linea(e.Data, true);
        proc.Start();
        procesos[reg.Id] = proc;
        proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
        try
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limite.CancelAfter(TimeSpan.FromMinutes(cfg.GetValue("Videos:MinutosMaximos", 30)));
            try { await proc.WaitForExitAsync(limite.Token); }
            catch (OperationCanceledException)
            {
                try { proc.Kill(true); } catch (InvalidOperationException) { }
                if (stop.IsCancellationRequested) throw;
                throw new TimeoutException("El render tardó demasiado y se detuvo.");
            }
        }
        finally { procesos.TryRemove(reg.Id, out _); }

        try { File.Delete(entrada); } catch (IOException) { }
        if (reg.Estado == "cancelado") { try { File.Delete(salida); } catch (IOException) { } return; }
        if (proc.ExitCode != 0 || !File.Exists(salida))
            throw new InvalidOperationException("No se pudo generar el video. " + (ultimaLinea.Length > 0 ? ultimaLinea : $"Código {proc.ExitCode}.") + $" Detalle en {bitacora}");

        // Fase 7: el archivo terminado debe cumplir la especificación de exportación; si no, no se entrega.
        var revision = Calidad.ValidadorCalidad.VerificarArchivo(verificacion, reg.VistaPrevia ? 0.5m : 1m);
        reg.Calidad = [.. (reg.Calidad ?? []).Where(x => x.Id != revision.Id), revision];
        await log.WriteLineAsync($"[{DateTime.Now:O}] Verificación: {revision.Estado} · {revision.Resumen} {string.Join(" ", revision.Problemas)}");
        if (revision.Estado == Calidad.ValidadorCalidad.Falla)
        {
            try { File.Delete(salida); } catch (IOException) { }
            throw new InvalidOperationException("El archivo no cumple el formato de exportación: " + string.Join(" ", revision.Problemas));
        }
        reg.Archivo = archivo;
        reg.Bytes = new FileInfo(salida).Length;
        reg.Estado = "listo"; reg.Etapa = "Listo"; reg.Progreso = 1;
        await log.WriteLineAsync($"[{DateTime.Now:O}] Listo en {inicio.Elapsed.TotalSeconds:0.0} s · {reg.Bytes / 1024 / 1024.0:0.0} MB");
        this.log.LogInformation("Video {Id} listo en {Seg:0.0} s ({Archivo})", reg.Id, inicio.Elapsed.TotalSeconds, archivo);
        if (reg.VistaPrevia) LimpiarPrevias();
    }

    /// <summary>Conserva solo las últimas 5 vistas previas.</summary>
    private void LimpiarPrevias()
    {
        foreach (var f in new DirectoryInfo(almacen.Previas).GetFiles("previa-*.mp4").OrderByDescending(f => f.CreationTimeUtc).Skip(5))
            try { f.Delete(); } catch (IOException) { }
    }
}
