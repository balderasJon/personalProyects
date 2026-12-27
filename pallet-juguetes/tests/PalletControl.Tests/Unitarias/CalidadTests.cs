using PalletControl.Servicios.Videos;
using PalletControl.Servicios.Videos.Calidad;
using PalletControl.Servicios.Videos.Storyboard;
using Xunit;

namespace PalletControl.Tests.Unitarias;

/// <summary>Fase 7: lectura de fotos originales, revisión de calidad antes del render y verificación del MP4 terminado.</summary>
public class CalidadTests : IDisposable
{
    private readonly string dir = Path.Combine(Path.GetTempPath(), "pallet-calidad-" + Guid.NewGuid().ToString("N")[..8]);
    public CalidadTests() => Directory.CreateDirectory(dir);
    public void Dispose() { try { Directory.Delete(dir, true); } catch (IOException) { } }

    // ---------- Cabeceras de imagen ----------

    private static byte[] Png(int w, int h)
    {
        var b = new byte[33];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }.CopyTo(b, 0);
        b[16] = (byte)(w >> 24); b[17] = (byte)(w >> 16); b[18] = (byte)(w >> 8); b[19] = (byte)w;
        b[20] = (byte)(h >> 24); b[21] = (byte)(h >> 16); b[22] = (byte)(h >> 8); b[23] = (byte)h;
        return b;
    }

    private static byte[] Jpeg(int w, int h, byte sof = 0xC0) =>
    [
        0xFF, 0xD8,
        0xFF, 0xE0, 0x00, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 0, 0, 1, 0, 1, 0, 0, // APP0 (16 bytes)
        0xFF, 0xC4, 0x00, 0x04, 0x00, 0x00,                                                              // DHT (no es SOF)
        0xFF, sof, 0x00, 0x11, 0x08, (byte)(h >> 8), (byte)h, (byte)(w >> 8), (byte)w, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1,
        0xFF, 0xD9,
    ];

    private static byte[] Webp(string tipo, byte[] datos)
    {
        var b = new byte[30];
        "RIFF"u8.CopyTo(b); "WEBP"u8.CopyTo(b.AsSpan(8)); System.Text.Encoding.ASCII.GetBytes(tipo).CopyTo(b, 12);
        datos.CopyTo(b, 30 - datos.Length);
        return b;
    }

    [Fact]
    public void Inspector_LeeLasDimensionesDeLaCabecera()
    {
        Assert.Equal(new InspectorImagen.Dimensiones(1200, 800, "PNG"), InspectorImagen.Leer(Png(1200, 800)));
        Assert.Equal(new InspectorImagen.Dimensiones(1024, 768, "JPG"), InspectorImagen.Leer(Jpeg(1024, 768)));
        Assert.Equal(new InspectorImagen.Dimensiones(640, 480, "JPG"), InspectorImagen.Leer(Jpeg(640, 480, 0xC2))); // progresivo
        Assert.Equal(new InspectorImagen.Dimensiones(300, 200, "GIF"), InspectorImagen.Leer([.. "GIF89a"u8, 0x2C, 0x01, 0xC8, 0x00, 0, 0, 0]));
        // VP8X: ancho-1 y alto-1 en 24 bits little-endian en los bytes 24..29
        var x = Webp("VP8X", [0x7F, 0x07, 0x00, 0x37, 0x04, 0x00]);
        Assert.Equal(new InspectorImagen.Dimensiones(1920, 1080, "WEBP"), InspectorImagen.Leer(x));
        // VP8 con pérdida: 14 bits en 26..29
        var y = Webp("VP8 ", [0x20, 0x03, 0x58, 0x02]);
        Assert.Equal(new InspectorImagen.Dimensiones(800, 600, "WEBP"), InspectorImagen.Leer(y));

        Assert.Null(InspectorImagen.Leer("hola mundo, no soy imagen"u8));
        Assert.Null(InspectorImagen.Leer(Png(0, 10)));
        Assert.Null(InspectorImagen.Leer(Path.Combine(dir, "no-existe.png")));
    }

    // ---------- Revisión antes del render ----------

    private static ProductoVideo Producto(string id, params FotoVideo[] fotos) => new(
        id, "C-" + id, "Robot " + id, "Robot de prueba", "Figuras", "Marca", 199m, null, null, null,
        fotos.FirstOrDefault(), fotos.Skip(1).ToList(), 1, "disponible", null, DateTime.UtcNow, false, []);

    private static StoryboardAnuncio Sb(string perfil = "divertido", params (string tipo, string transicion)[] escenas)
    {
        var lista = escenas.Length > 0 ? escenas :
        [
            ("hook", "fundido"), ("exhibicion", "deslizar"), ("precio", "fundido"), ("llamado", "fundido"), ("cierre_marca", "corte"),
        ];
        return new StoryboardAnuncio
        {
            Perfil = perfil, Titulo = "Prueba", Musica = new MusicaStoryboard { Pista = "alegre", Volumen = 0.4m },
            Escenas = lista.Select((e, i) => new EscenaStoryboard
            {
                Id = "e" + i, Tipo = e.tipo, DuracionSeg = 2m, Transicion = e.transicion,
                ProductoId = e.tipo is "exhibicion" or "precio" or "detalle" ? "p1" : null,
                FotoId = e.tipo is "exhibicion" or "precio" or "detalle" ? "f1" : null,
            }).ToList(),
        };
    }

    private ReporteCalidad Revisar(StoryboardAnuncio sb, byte[]? foto, ConfiguracionVideo? cfg = null)
    {
        var archivo = "foto.png";
        if (foto is not null) File.WriteAllBytes(Path.Combine(dir, archivo), foto);
        var productos = new Dictionary<string, ProductoVideo> { ["p1"] = Producto("p1", new FotoVideo("f1", archivo, true, "producto")) };
        cfg ??= new ConfiguracionVideo { NombreComercial = "Juguetes Pallet", WhatsApp = "5512345678" };
        return ValidadorCalidad.Revisar(sb, productos, cfg, a => foto is null ? null : Path.Combine(dir, a), null, null);
    }

    private static RevisionCalidad R(ReporteCalidad r, string id) => r.Revisiones.Single(x => x.Id == id);

    [Fact]
    public void Revisar_AnuncioCorrecto_TodoEnOrden()
    {
        var r = Revisar(Sb(), Png(1200, 800));
        Assert.True(r.Apto);
        Assert.Equal(["fotos", "identidad", "legibilidad", "transiciones", "audio", "cierre", "formato"], r.Revisiones.Select(x => x.Id));
        Assert.All(r.Revisiones, x => Assert.Equal(ValidadorCalidad.Ok, x.Estado));
        Assert.Contains("1 fotografía", R(r, "fotos").Resumen);
        Assert.Contains("1080 × 1920, 30 FPS, H.264", R(r, "formato").Resumen);
    }

    [Fact]
    public void Fotos_ResolucionBajaEsAviso_FaltanteEsError()
    {
        var media = R(Revisar(Sb(), Png(640, 480)), "fotos");
        Assert.Equal(ValidadorCalidad.Aviso, media.Estado);
        Assert.Contains("640×480", media.Problemas[0]);

        var mini = R(Revisar(Sb(), Png(300, 300)), "fotos");
        Assert.Equal(ValidadorCalidad.Aviso, mini.Estado);
        Assert.Contains("más pequeña para no pixelarse", mini.Problemas[0]);

        var alargada = R(Revisar(Sb(), Png(3200, 900)), "fotos");
        Assert.Equal(ValidadorCalidad.Aviso, alargada.Estado);
        Assert.Contains("muy alargada", alargada.Problemas[0]);

        var faltante = Revisar(Sb(), null);
        Assert.False(faltante.Apto);
        Assert.Equal(ValidadorCalidad.Falla, R(faltante, "fotos").Estado);

        var noImagen = Revisar(Sb(), "texto"u8.ToArray());
        Assert.Equal(ValidadorCalidad.Falla, R(noImagen, "fotos").Estado);
    }

    [Fact]
    public void Transiciones_CortesSecos()
    {
        // 3 cortes: error (además del validador del storyboard, que ya lo impide)
        var muchos = Revisar(Sb("explosivo", ("hook", "corte"), ("exhibicion", "corte"), ("precio", "corte"), ("llamado", "fundido"), ("cierre_marca", "corte")), Png(1200, 800));
        Assert.False(muchos.Apto);
        Assert.Contains("3 cortes secos", R(muchos, "transiciones").Problemas[0]);

        // Perfil premium con un corte: aviso
        var premium = R(Revisar(Sb("premium", ("hook", "corte"), ("exhibicion", "fundido"), ("precio", "fundido"), ("llamado", "fundido"), ("cierre_marca", "corte")), Png(1200, 800)), "transiciones");
        Assert.Equal(ValidadorCalidad.Aviso, premium.Estado);
        Assert.Contains("escena 1", premium.Problemas[0]);

        // Corte hacia el cierre: aviso
        var cierre = R(Revisar(Sb("divertido", ("hook", "fundido"), ("exhibicion", "fundido"), ("precio", "fundido"), ("llamado", "corte"), ("cierre_marca", "corte")), Png(1200, 800)), "transiciones");
        Assert.Equal(ValidadorCalidad.Aviso, cierre.Estado);
        Assert.Contains("cierre de marca", cierre.Problemas[0]);
        // La transición de la última escena no cuenta
        Assert.Contains("4 de 4 cambios", R(Revisar(Sb(), Png(1200, 800)), "transiciones").Resumen);
    }

    [Fact]
    public void Cierre_Audio_E_Identidad()
    {
        var sinCierre = Revisar(Sb("divertido", ("hook", "fundido"), ("exhibicion", "fundido"), ("precio", "fundido"), ("llamado", "fundido")), Png(1200, 800));
        Assert.Equal(ValidadorCalidad.Falla, R(sinCierre, "cierre").Estado);

        var sinLlamadoAntes = R(Revisar(Sb("divertido", ("hook", "fundido"), ("exhibicion", "fundido"), ("llamado", "fundido"), ("precio", "fundido"), ("cierre_marca", "corte")), Png(1200, 800)), "cierre");
        Assert.Equal(ValidadorCalidad.Aviso, sinLlamadoAntes.Estado);

        var sinIdentidad = R(Revisar(Sb(), Png(1200, 800), new ConfiguracionVideo()), "cierre");
        Assert.Equal(ValidadorCalidad.Aviso, sinIdentidad.Estado);
        Assert.Contains("nombre comercial", sinIdentidad.Problemas[0]);

        var mudo = R(Revisar(Sb(), Png(1200, 800), new ConfiguracionVideo { NombreComercial = "X", Musica = false, Efectos = false }), "audio");
        Assert.Equal(ValidadorCalidad.Aviso, mudo.Estado);
        Assert.Contains("silencio", mudo.Problemas[0]);

        var logoRoto = Revisar(Sb(), Png(1200, 800), new ConfiguracionVideo { NombreComercial = "X", Logo = "logo.png" });
        Assert.Equal(ValidadorCalidad.Aviso, R(logoRoto, "identidad").Estado);
        Assert.True(logoRoto.Apto); // un aviso no bloquea

        var contrasteMalo = new ConfiguracionVideo { NombreComercial = "X" };
        contrasteMalo.Identidad.Colores.Texto = "#FFFF00";
        contrasteMalo.Identidad.Colores.Fondo = "#FFFFFF";
        var r = Revisar(Sb(), Png(1200, 800), contrasteMalo);
        Assert.False(r.Apto);
        Assert.Equal(ValidadorCalidad.Falla, R(r, "legibilidad").Estado);
    }

    // ---------- Verificación del MP4 terminado ----------

    private const string MedidaBuena = """
        {"esperadoSeg":13.87,"video":{"codec":"h264","ancho":1080,"alto":1920,"fps":30,"pixeles":"yuv420p","color":"bt709","inicio":0,"duracion":13.866667},
         "audio":{"codec":"aac","muestreo":48000,"canales":2,"inicio":0,"duracion":13.866667},"duracion":13.866667}
        """;

    [Fact]
    public void Archivo_CumpleLaEspecificacion()
    {
        var m = ValidadorCalidad.LeerVerificacion(MedidaBuena.ReplaceLineEndings(""));
        var r = ValidadorCalidad.VerificarArchivo(m);
        Assert.Equal(ValidadorCalidad.Ok, r.Estado);
        Assert.Equal("1080×1920, 30 FPS, H.264 yuv420p, BT709, audio AAC 48 kHz. Duración 13.87 s; audio y video sincronizados (diferencia 0.000 s).", r.Resumen);

        // Vista previa en video: media resolución
        var previa = MedidaBuena.Replace("\"ancho\":1080,\"alto\":1920", "\"ancho\":540,\"alto\":960");
        Assert.Equal(ValidadorCalidad.Ok, ValidadorCalidad.VerificarArchivo(ValidadorCalidad.LeerVerificacion(previa), 0.5m).Estado);
        Assert.Equal(ValidadorCalidad.Falla, ValidadorCalidad.VerificarArchivo(ValidadorCalidad.LeerVerificacion(previa)).Estado);
    }

    [Theory]
    [InlineData("\"fps\":30", "\"fps\":25", "25 FPS")]
    [InlineData("\"codec\":\"h264\"", "\"codec\":\"hevc\"", "H.264")]
    [InlineData("\"pixeles\":\"yuv420p\"", "\"pixeles\":\"yuv444p\"", "yuv420p")]
    [InlineData("\"color\":\"bt709\"", "\"color\":\"bt470bg\"", "BT.709")]
    [InlineData("\"codec\":\"aac\"", "\"codec\":\"mp3\"", "AAC")]
    [InlineData("\"canales\":2,\"inicio\":0", "\"canales\":2,\"inicio\":0.5", "no empieza junto")]
    [InlineData("\"canales\":2,\"inicio\":0,\"duracion\":13.866667", "\"canales\":2,\"inicio\":0,\"duracion\":12.5", "no duran lo mismo")]
    [InlineData("\"esperadoSeg\":13.87", "\"esperadoSeg\":15", "se esperaban 15.00 s")]
    public void Archivo_FueraDeEspecificacion_EsError(string original, string cambio, string fragmento)
    {
        var json = MedidaBuena.ReplaceLineEndings("");
        Assert.Contains(original, json);
        var r = ValidadorCalidad.VerificarArchivo(ValidadorCalidad.LeerVerificacion(json.Replace(original, cambio)));
        Assert.Equal(ValidadorCalidad.Falla, r.Estado);
        Assert.Contains(r.Problemas, p => p.Contains(fragmento));
    }

    [Fact]
    public void Archivo_SinAudioEsError_SinMedicionEsAviso()
    {
        var sinAudio = ValidadorCalidad.LeerVerificacion(MedidaBuena.Replace("\"audio\":{\"codec\":\"aac\",\"muestreo\":48000,\"canales\":2,\"inicio\":0,\"duracion\":13.866667}", "\"audio\":null"));
        Assert.NotNull(sinAudio);
        var r = ValidadorCalidad.VerificarArchivo(sinAudio);
        Assert.Equal(ValidadorCalidad.Falla, r.Estado);
        Assert.Contains("El archivo no tiene pista de audio.", r.Problemas);

        Assert.Equal(ValidadorCalidad.Aviso, ValidadorCalidad.VerificarArchivo(null).Estado);
        var conError = ValidadorCalidad.VerificarArchivo(ValidadorCalidad.LeerVerificacion("{\"esperadoSeg\":10,\"error\":\"ffprobe no disponible\"}"));
        Assert.Equal(ValidadorCalidad.Aviso, conError.Estado);
        Assert.Equal(["ffprobe no disponible"], conError.Problemas);
        Assert.Null(ValidadorCalidad.LeerVerificacion("no es json"));
    }
}
