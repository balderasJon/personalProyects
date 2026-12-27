using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PalletControl.Data;
using PalletControl.Endpoints;
using PalletControl.Models;
using PalletControl.Servicios;

// La raíz de la aplicación es la carpeta que contiene wwwroot/index.html: junto al ejecutable si está
// publicada, o la carpeta del proyecto (subiendo desde bin/Debug/net8.0) en desarrollo. Así funciona
// igual con dotnet run, F5 de VS Code / Visual Studio o doble clic, sin importar la carpeta de inicio.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = BuscarRaiz()
});
// Secretos locales del usuario (p. ej. Videos:Claude:ApiKey), fuera del repositorio. .NET solo los carga en
// Development; esta app corre en Production en el equipo del negocio, así que se agregan siempre (opcionales).
builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);

// Base de datos SQLite en un solo archivo (por defecto ./datos/pallet.db).
// Una ruta relativa se resuelve contra la carpeta de la aplicación, no contra donde se lanzó.
var csb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Pallet") ?? "Data Source=datos/pallet.db");
if (!Path.IsPathRooted(csb.DataSource))
    csb.DataSource = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
var dbPath = Path.GetFullPath(csb.DataSource);
var dbDir = Path.GetDirectoryName(dbPath)!;
Directory.CreateDirectory(dbDir);
csb.DataSource = dbPath;
var cs = csb.ToString();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cs));

// Inicio de sesión local con cookie (decisión 11.2).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "pallet.sesion";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(12);
        o.SlidingExpiration = true;
        // Es una API: sin redirecciones, solo códigos de estado.
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
        o.Events.OnValidatePrincipal = AuthApi.ValidarSesionAsync;
    });
builder.Services.AddAuthorization();
builder.Services.AddHttpClient<BuscadorCodigoBarras>(h =>
{
    h.Timeout = TimeSpan.FromSeconds(12);
    h.DefaultRequestHeaders.UserAgent.ParseAdd("PalletControl/1.0");
    h.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});

builder.Services.AddHttpClient<TipoCambioDof>(h =>
{
    h.Timeout = TimeSpan.FromSeconds(10);
    h.DefaultRequestHeaders.UserAgent.ParseAdd("PalletControl/1.0");
    h.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});
builder.Services.AddHttpClient("imagenes", h =>
{
    h.Timeout = TimeSpan.FromSeconds(15);
    h.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; PalletControl/1.0)");
    h.DefaultRequestHeaders.Accept.ParseAdd("image/*");
});
builder.Services.AddHttpClient<Traductor>(h =>
{
    h.Timeout = TimeSpan.FromSeconds(15);
    h.DefaultRequestHeaders.UserAgent.ParseAdd("PalletControl/1.0");
});
// Fase 5: integraciones por API oficial. Las credenciales se cifran con Data Protection; las claves viven junto a los datos
// (en Windows, además protegidas con DPAPI de la cuenta del usuario).
var dpb = builder.Services.AddDataProtection().SetApplicationName("PalletControl")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dbDir, "claves")));
if (OperatingSystem.IsWindows()) dpb.ProtectKeysWithDpapi();
builder.Services.AddHttpClient("integraciones", h =>
{
    h.Timeout = TimeSpan.FromSeconds(30);
    h.DefaultRequestHeaders.UserAgent.ParseAdd("PalletControl/1.0");
});
builder.Services.AddSingleton<PalletControl.Servicios.Integraciones.IConector, PalletControl.Servicios.Integraciones.ConectorMercadoLibre>();
builder.Services.AddSingleton<PalletControl.Servicios.Integraciones.IConector, PalletControl.Servicios.Integraciones.ConectorMeta>();
builder.Services.AddScoped<PalletControl.Servicios.Integraciones.ServicioIntegraciones>();
var imgDir = Path.Combine(dbDir, "imagenes");
Directory.CreateDirectory(imgDir);
builder.Services.AddSingleton(new AlmacenImagenes(imgDir));
// Generador de videos promocionales (Remotion): consulta de productos, fotos, historial y cola de render.
builder.Services.AddSingleton(new PalletControl.Servicios.Videos.AlmacenVideos(Path.Combine(dbDir, "videos")));
builder.Services.AddSingleton<PalletControl.Servicios.Videos.FotosVideo>();
builder.Services.AddScoped<PalletControl.Servicios.Videos.CatalogoVideo>();
builder.Services.AddSingleton<PalletControl.Servicios.Videos.Creativo.IModeloCreativo, PalletControl.Servicios.Videos.Creativo.ModeloClaude>();
builder.Services.AddScoped<PalletControl.Servicios.Videos.Creativo.MotorCreativo>();
builder.Services.AddSingleton<PalletControl.Servicios.Videos.RenderizadorVideos>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<PalletControl.Servicios.Videos.RenderizadorVideos>());
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 30 * 1024 * 1024);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    Esquema.Actualizar(db, Path.Combine(dbDir, "respaldos"));
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
    if (db.Configuracion.Find(1) is null) db.Configuracion.Add(new Configuracion());
    if (db.Version.Find(1) is null) db.Version.Add(new VersionDatos());
    db.SaveChanges();

    // Respaldo automático al arrancar: una copia por día, se conservan las últimas N.
    var conservar = app.Configuration.GetValue("Respaldos:Conservar", 14);
    if (conservar > 0)
    {
        var dir = Path.Combine(dbDir, "respaldos");
        Directory.CreateDirectory(dir);
        var destino = Path.Combine(dir, $"pallet-{DateTime.Now:yyyy-MM-dd}.db");
        if (!File.Exists(destino))
            db.Database.ExecuteSqlRaw("VACUUM INTO {0}", destino);
        foreach (var viejo in Directory.GetFiles(dir, "pallet-*.db").OrderDescending().Skip(conservar))
            File.Delete(viejo);
    }
}

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseAuthentication();
// Sin inicio de sesión (decisión del usuario, 2026-11-20): con Auth:Requerido = false cada petición entra como el
// usuario local, sin pedir contraseña. Para volver a pedirla, pon "Auth": { "Requerido": true } en appsettings.json.
if (!app.Configuration.GetValue("Auth:Requerido", false))
{
    var local = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
    [
        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, "local"),
        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "local"),
        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.GivenName, "Usuario local"),
    ], "SinLogin"));
    app.Use(async (ctx, next) =>
    {
        if (ctx.User.Identity?.IsAuthenticated != true) ctx.User = local;
        await next();
    });
}
app.UseAuthorization();
// Las fotos también requieren sesión.
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/imagenes") && ctx.User.Identity?.IsAuthenticated != true)
    {
        ctx.Response.StatusCode = 401;
        return;
    }
    await next();
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(imgDir),
    RequestPath = "/imagenes"
});
app.MapAuth();
app.MapApi();
app.MapPallets();
app.MapPrecios();
app.MapVentas();
app.MapComercial();
app.MapIntegraciones();
app.MapSugerenciaPrecio();
app.MapBorrado();
app.MapVideos();

app.Lifetime.ApplicationStarted.Register(() =>
{
    var puerto = app.Urls.Select(u => new Uri(u.Replace("0.0.0.0", "localhost").Replace("[::]", "localhost")).Port).FirstOrDefault(5080);
    Console.WriteLine();
    Console.WriteLine("  Control Pallet de Juguetes en ejecución");
    Console.WriteLine($"  En esta computadora:  http://localhost:{puerto}");
    foreach (var ip in IpsLocales())
        Console.WriteLine($"  Desde la red local:   http://{ip}:{puerto}");
    Console.WriteLine($"  Base de datos:        {Path.GetFullPath(dbPath)}");
    Console.WriteLine("  Para detener: Ctrl+C");
    Console.WriteLine();
});

app.Run();

static string? BuscarRaiz()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    for (var i = 0; dir is not null && i < 6; i++, dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "wwwroot", "index.html")))
            return dir.FullName;
    return null; // se usa la carpeta actual
}

static IEnumerable<IPAddress> IpsLocales() =>
    NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(n => n.GetIPProperties().UnicastAddresses)
        .Select(a => a.Address)
        .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
