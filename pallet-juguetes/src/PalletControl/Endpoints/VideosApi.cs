using System.Security.Claims;
using Microsoft.AspNetCore.StaticFiles;
using PalletControl.Servicios;
using PalletControl.Servicios.Videos;

namespace PalletControl.Endpoints;

public record ConfiguracionVideoIn(
    string? NombreComercial, string? Telefono, string? WhatsApp, string? Facebook, string? Instagram, string? TikTok,
    string? TextoIntro, string? CierreTitulo, string? CierreLinea1, string? CierreLinea2,
    bool Musica, decimal VolumenMusica, bool Efectos, bool MostrarPrecioTiendas, string? PlataformaPrecios,
    decimal SegundosPorProducto, int MaxProductos);

public record GenerarVideoIn(SolicitudSeleccion Seleccion, string? Formato, bool VistaPrevia = false);

/// <summary>
/// Generador de videos promocionales (Remotion). Solo lectura de productos y precios: este módulo no modifica la BD.
/// La conexión con la BD ocurre aquí, en el backend; el navegador y Remotion reciben datos ya validados.
/// </summary>
public static class VideosApi
{
    private const long MaxLogo = 2 * 1024 * 1024, MaxMusica = 15 * 1024 * 1024;
    private static string T(string? s, int max) => (s ?? "").Trim() is var t && t.Length > max ? t[..max] : (s ?? "").Trim();
    private static IResult Mal(string m) => Results.BadRequest(new Error(m));

    public static void MapVideos(this WebApplication app)
    {
        var api = app.MapGroup("/api/videos").RequireAuthorization();
        api.MapStoryboard(); // contrato del storyboard de anuncios (catálogo, esquema y validación)
        api.MapCreativo();   // motor creativo: propuestas y regeneración de escenas
        api.MapIdentidad();  // identidad visual de los anuncios (colores, tipografía, cierre, llamado)
        api.MapAnuncio();    // editor de anuncios: vista previa sin render y archivos del reproductor

        // Estado del generador: requisitos, formatos, modalidades y configuración.
        api.MapGet("/estado", async (AlmacenVideos alm, RenderizadorVideos r) => Results.Ok(new
        {
            requisitos = r.Requisitos(),
            proyecto = r.Proyecto(),
            formatos = FormatosVideo.Todos,
            modalidades = Modalidades.Todas.Select(m => new { id = m, nombre = Modalidades.Nombre(m) }),
            ordenes = SeleccionVideo.Ordenes,
            configuracion = await alm.ConfiguracionAsync(),
            exportacion = new { contenedor = "mp4", codec = FormatosVideo.Codec, fps = FormatosVideo.Fps, ancho = FormatosVideo.Ancho, alto = FormatosVideo.Alto, relacion = "9:16" },
        }));

        // 1-2. Catálogo consultado de la BD (con motivos de exclusión para mostrarlos en la interfaz).
        api.MapGet("/productos", async (CatalogoVideo cat, AlmacenVideos alm, CancellationToken ct) =>
        {
            var cfg = await alm.ConfiguracionAsync();
            var lista = await cat.ConsultarAsync(cfg, ct);
            return Results.Ok(new
            {
                productos = lista.Select(p => Vista(p)),
                categorias = lista.GroupBy(p => p.Categoria).OrderBy(g => g.Key == CatalogoVideo.SinCategoria).ThenBy(g => g.Key)
                    .Select(g => new { nombre = g.Key, total = g.Count(), aptos = g.Count(p => p.Motivos.Count == 0) }),
            });
        });

        // 3. Selección: qué juguetes entrarían al video con esa modalidad, filtros y orden.
        api.MapPost("/seleccion", async (SolicitudSeleccion s, CatalogoVideo cat, AlmacenVideos alm, CancellationToken ct) =>
        {
            try
            {
                var cfg = await alm.ConfiguracionAsync();
                var r = SeleccionVideo.Seleccionar(await cat.ConsultarAsync(cfg, ct), s, cfg);
                return Results.Ok(new
                {
                    r.Modalidad, productos = r.Productos.Select(p => Vista(p)), r.Descartados, r.Avisos,
                    duracionSeg = Duracion(r.Productos.Count, cfg.SegundosPorProducto),
                });
            }
            catch (ErrorNegocio e) { return Mal(e.Message); }
        });

        // Destacados (lista propia del módulo; no cambia la BD).
        api.MapPut("/destacados/{id}", async (string id, bool destacado, AlmacenVideos alm, Data.AppDbContext db) =>
        {
            if (await db.Productos.FindAsync(id) is null) return Results.NotFound(new Error("El juguete no existe."));
            var c = await alm.ModificarConfiguracionAsync(c =>
            {
                c.Destacados.Remove(id);
                if (destacado) c.Destacados.Add(id);
            });
            return Results.Ok(new { destacados = c.Destacados });
        });

        // Configuración de marca, textos, audio y reglas de precio a mostrar.
        api.MapPut("/configuracion", async (ConfiguracionVideoIn i, AlmacenVideos alm, Data.AppDbContext db) =>
        {
            if (i.SegundosPorProducto is < 2 or > 8) return Mal("Cada juguete debe durar entre 2 y 8 segundos.");
            if (i.MaxProductos is < 1 or > 60) return Mal("El máximo de juguetes por video debe estar entre 1 y 60.");
            if (i.VolumenMusica is < 0 or > 1) return Mal("El volumen debe estar entre 0 y 1.");
            var plat = T(i.PlataformaPrecios, 40);
            if (plat.Length > 0 && !db.Plataformas.Any(p => p.Codigo == plat)) return Mal("La plataforma de precios no existe.");
            var c = await alm.ModificarConfiguracionAsync(c =>
            {
                c.NombreComercial = T(i.NombreComercial, 60); c.Telefono = T(i.Telefono, 30); c.WhatsApp = T(i.WhatsApp, 30);
                c.Facebook = T(i.Facebook, 60); c.Instagram = T(i.Instagram, 60); c.TikTok = T(i.TikTok, 60);
                c.TextoIntro = T(i.TextoIntro, 60) is { Length: > 0 } a ? a : new ConfiguracionVideo().TextoIntro;
                c.CierreTitulo = T(i.CierreTitulo, 60) is { Length: > 0 } b ? b : new ConfiguracionVideo().CierreTitulo;
                c.CierreLinea1 = T(i.CierreLinea1, 80); c.CierreLinea2 = T(i.CierreLinea2, 80);
                c.Musica = i.Musica; c.VolumenMusica = i.VolumenMusica; c.Efectos = i.Efectos;
                c.MostrarPrecioTiendas = i.MostrarPrecioTiendas; c.PlataformaPrecios = plat;
                c.SegundosPorProducto = Math.Round(i.SegundosPorProducto, 1); c.MaxProductos = i.MaxProductos;
            });
            return Results.Ok(c);
        });

        // Logotipo (PNG, JPG o WEBP) y música propia (MP3, WAV, M4A u OGG; con licencia de uso comercial).
        api.MapPost("/logo", (HttpRequest req, AlmacenVideos alm, CancellationToken ct) =>
            Subir(req, alm, alm.Marca, "logo", MaxLogo, [".png", ".jpg", ".jpeg", ".webp"], (c, n) => c.Logo = n, ct)).DisableAntiforgery();
        api.MapDelete("/logo", async (AlmacenVideos alm) => { await alm.ModificarConfiguracionAsync(c => c.Logo = null); return Results.NoContent(); });
        api.MapGet("/logo", async (AlmacenVideos alm) =>
            AlmacenVideos.Archivo(alm.Marca, (await alm.ConfiguracionAsync()).Logo) is { } r ? Results.File(r, Tipo(r)) : Results.NotFound());
        api.MapPost("/musica", async (HttpRequest req, AlmacenVideos alm, CancellationToken ct) =>
        {
            if (req.HasFormContentType && (await req.ReadFormAsync(ct))["licencia"] != "si")
                return Mal("Confirma que tienes licencia para usar esta música con fines comerciales.");
            return await Subir(req, alm, alm.Audio, "musica", MaxMusica, [".mp3", ".wav", ".m4a", ".ogg"], (c, n) => c.MusicaArchivo = n, ct);
        }).DisableAntiforgery();
        api.MapDelete("/musica", async (AlmacenVideos alm) => { await alm.ModificarConfiguracionAsync(c => c.MusicaArchivo = null); return Results.NoContent(); });

        // 7-8. Generar (vista previa a media resolución o MP4 final) y seguir el avance.
        api.MapPost("/generar", async (GenerarVideoIn i, CatalogoVideo cat, AlmacenVideos alm, RenderizadorVideos rend, FotosVideo fotos,
            ClaimsPrincipal user, ILogger<RenderizadorVideos> log, CancellationToken ct) =>
        {
            var formato = FormatosVideo.Buscar(i.Formato ?? "instagram_reels");
            if (formato is null) return Mal("Formato no válido.");
            if (i.Seleccion is null) return Mal("Falta la selección de juguetes.");
            var faltan = rend.Requisitos();
            if (faltan.Count > 0) return Results.Json(new Error(string.Join(" ", faltan)), statusCode: 503);
            var cfg = await alm.ConfiguracionAsync();
            ResultadoSeleccion sel;
            try { sel = SeleccionVideo.Seleccionar(await cat.ConsultarAsync(cfg, ct), i.Seleccion, cfg); }
            catch (ErrorNegocio e) { return Mal(e.Message); }
            if (sel.Productos.Count == 0) return Mal(sel.Avisos.LastOrDefault() ?? "No hay juguetes para el video.");

            var lista = i.VistaPrevia ? sel.Productos.Take(4).ToList() : sel.Productos.ToList();
            var medios = rend.NuevosMedios();
            var productos = new List<ProductoProps>();
            foreach (var p in lista)
            {
                var ruta = fotos.Ruta(p.FotoPrincipal!.Archivo);
                if (ruta is null) continue; // se borró entre la consulta y ahora
                var (anterior, tipo) = Servicios.Videos.Anuncio.ArmadorAnuncio.PrecioComparacion(p, cfg);
                productos.Add(new ProductoProps(p.Id, p.Nombre, p.Categoria, p.PrecioAnunciado, anterior, tipo,
                    RenderizadorVideos.UrlMedio(medios, "imagenes", p.FotoPrincipal.Archivo, ruta)));
            }
            if (productos.Count == 0) return Mal("Las fotografías de los juguetes seleccionados ya no están disponibles.");

            string? logo = AlmacenVideos.Archivo(alm.Marca, cfg.Logo) is { } rl ? RenderizadorVideos.UrlMedio(medios, "marca", cfg.Logo!, rl) : null;
            string? musica = cfg.Musica && AlmacenVideos.Archivo(alm.Audio, cfg.MusicaArchivo) is { } rm ? RenderizadorVideos.UrlMedio(medios, "audio", cfg.MusicaArchivo!, rm) : null;
            var etiqueta = sel.Modalidad switch
            {
                Modalidades.Ofertas => "OFERTA",
                Modalidades.Novedades => "¡NUEVO!",
                Modalidades.Categoria => i.Seleccion.Categoria?.Trim().ToUpperInvariant(),
                _ => null,
            };
            var props = new PropsVideo(formato.Id, formato.ZonaSuperior, formato.ZonaInferior, sel.Modalidad, etiqueta,
                new MarcaProps(cfg.NombreComercial, cfg.Telefono, cfg.WhatsApp, cfg.Facebook, cfg.Instagram, cfg.TikTok, logo),
                new TextosProps(cfg.TextoIntro, cfg.CierreTitulo, cfg.CierreLinea1, cfg.CierreLinea2),
                new AudioProps(cfg.Musica, musica, cfg.VolumenMusica, cfg.Efectos),
                cfg.SegundosPorProducto, productos);

            var reg = new RegistroVideo
            {
                Id = Inventario.NuevoId(),
                Usuario = user.Identity?.Name ?? "",
                Modalidad = sel.Modalidad,
                Categoria = sel.Modalidad == Modalidades.Categoria ? i.Seleccion.Categoria : null,
                Formato = formato.Id,
                VistaPrevia = i.VistaPrevia,
                DuracionSeg = Duracion(productos.Count, cfg.SegundosPorProducto),
                Productos = productos.Select(p => new ProductoRegistro(p.Id, p.Nombre, p.Precio)).ToList(),
            };
            await rend.EncolarAsync(reg, props, formato.Composicion, medios);
            return Results.Accepted($"/api/videos/trabajos/{reg.Id}", new { reg.Id, avisos = sel.Avisos, descartados = sel.Descartados.Count });
        });

        api.MapGet("/trabajos/{id}", async (string id, RenderizadorVideos rend, AlmacenVideos alm) =>
            rend.Trabajo(id) is { } t ? Results.Ok(t)
            : (await alm.HistorialAsync()).FirstOrDefault(x => x.Id == id) is { } h ? Results.Ok(h)
            : Results.NotFound(new Error("No existe ese video.")));
        api.MapPost("/trabajos/{id}/cancelar", (string id, RenderizadorVideos rend) =>
            rend.Cancelar(id) ? Results.NoContent() : Results.Conflict(new Error("El video ya terminó.")));

        // Archivo de un trabajo (vista previa o final). ?descargar=1 lo baja como adjunto.
        api.MapGet("/trabajos/{id}/archivo", async (string id, bool? descargar, RenderizadorVideos rend, AlmacenVideos alm) =>
        {
            var r = rend.Trabajo(id) ?? (await alm.HistorialAsync()).FirstOrDefault(x => x.Id == id);
            if (r is null || r.Estado != "listo") return Results.NotFound(new Error("El video no está listo."));
            var ruta = AlmacenVideos.Archivo(r.VistaPrevia ? alm.Previas : alm.Salidas, r.Archivo);
            if (ruta is null) return Results.NotFound(new Error("El archivo del video ya no existe."));
            return Results.File(ruta, "video/mp4", descargar == true ? r.Archivo : null, enableRangeProcessing: true);
        });

        // 9. Historial de videos generados.
        api.MapGet("/historial", async (AlmacenVideos alm, RenderizadorVideos rend) =>
            Results.Ok((await alm.HistorialAsync()).Select(h => rend.Trabajo(h.Id) ?? h).Select(h => new
            {
                h.Id, h.CreadoUtc, h.TerminadoUtc, h.Usuario, h.Modalidad, modalidadNombre = Modalidades.Nombre(h.Modalidad), h.Categoria,
                h.Formato, formatoNombre = FormatosVideo.Buscar(h.Formato)?.Nombre ?? h.Formato, h.Estado, h.Progreso, h.Etapa, h.Error,
                h.Archivo, h.Bytes, h.DuracionSeg, totalProductos = h.Productos.Count, h.Productos,
                h.Titulo, h.Calidad,
                existe = AlmacenVideos.Archivo(alm.Salidas, h.Archivo) is not null,
            })));
        api.MapDelete("/historial/{id}", async (string id, AlmacenVideos alm, RenderizadorVideos rend) =>
        {
            rend.Cancelar(id);
            return await alm.BorrarRegistroAsync(id) ? Results.NoContent() : Results.NotFound(new Error("No existe ese video."));
        });

        // Medios para el renderizador (sin sesión: el token aleatorio solo vale para los archivos del trabajo en curso).
        app.MapGet("/videos-medios/{token}/{tipo}/{archivo}", (string token, string tipo, string archivo, RenderizadorVideos rend) =>
            rend.Medio(token, tipo, archivo) is { } ruta ? Results.File(ruta, Tipo(ruta)) : Results.NotFound());
    }

    public static decimal Duracion(int productos, decimal segundosPorProducto) =>
        productos == 0 ? 0 : 2m + productos * segundosPorProducto + 3m;

    private static object Vista(ProductoVideo p) => new
    {
        p.Id, p.Codigo, p.Nombre, p.Descripcion, p.Categoria, p.Marca,
        precio = p.Precio, precioPromocional = p.PrecioPromocional, precioAnterior = p.PrecioAnterior, precioTiendas = p.PrecioTiendas,
        precioAnunciado = p.PrecioAnunciado,
        foto = p.FotoPrincipal is null ? null : "/imagenes/" + p.FotoPrincipal.Archivo,
        fotosAdicionales = p.FotosAdicionales.Select(f => "/imagenes/" + f.Archivo),
        // Fotos originales con su id (el storyboard las referencia por id; la principal va primero).
        fotos = (p.FotoPrincipal is null ? [] : new[] { p.FotoPrincipal }).Concat(p.FotosAdicionales)
            .Select(f => new { id = f.Id, url = "/imagenes/" + f.Archivo, principal = f.Principal }),
        p.Disponibles, p.EstadoComercial, fechaAlta = p.FechaAlta, p.Destacado,
        apto = p.Motivos.Count == 0,
        motivos = p.Motivos.Select(MotivosExclusion.Texto),
        codigosMotivo = p.Motivos,
    };

    private static string Tipo(string ruta) =>
        new FileExtensionContentTypeProvider().TryGetContentType(ruta, out var t) ? t : "application/octet-stream";

    private static async Task<IResult> Subir(HttpRequest req, AlmacenVideos alm, string carpeta, string prefijo, long max, string[] extensiones,
        Action<ConfiguracionVideo, string> asignar, CancellationToken ct)
    {
        if (!req.HasFormContentType) return Mal("Envía el archivo como formulario.");
        var form = await req.ReadFormAsync(ct);
        var f = form.Files.FirstOrDefault();
        if (f is null || f.Length == 0) return Mal("Elige un archivo.");
        if (f.Length > max) return Mal($"El archivo supera {max / 1024 / 1024} MB.");
        var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
        if (!extensiones.Contains(ext)) return Mal("Formato no admitido. Usa: " + string.Join(", ", extensiones));
        await using var s = f.OpenReadStream();
        using var ms = new MemoryStream();
        await s.CopyToAsync(ms, ct);
        var datos = ms.ToArray();
        if (prefijo == "logo")
        {
            var real = AlmacenImagenes.Extension(datos);
            if (real is null or ".gif") return Mal("El archivo no es una imagen PNG, JPG o WEBP válida.");
            ext = real;
        }
        var nombre = $"{prefijo}-{DateTime.Now:yyyyMMddHHmmss}{ext}";
        await File.WriteAllBytesAsync(Path.Combine(carpeta, nombre), datos, ct);
        string? anterior = null;
        await alm.ModificarConfiguracionAsync(c => { anterior = prefijo == "logo" ? c.Logo : c.MusicaArchivo; asignar(c, nombre); });
        // Dos subidas en el mismo segundo generan el mismo nombre: el «anterior» es el archivo nuevo y no se borra.
        if (anterior != nombre && AlmacenVideos.Archivo(carpeta, anterior) is { } viejo) File.Delete(viejo);
        return Results.Ok(new { archivo = nombre });
    }
}
