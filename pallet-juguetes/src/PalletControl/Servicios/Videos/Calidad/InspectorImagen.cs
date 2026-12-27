namespace PalletControl.Servicios.Videos.Calidad;

/// <summary>
/// Lee el ancho y alto de una imagen desde su cabecera (JPG, PNG, GIF, WEBP), sin decodificarla ni usar librerías.
/// Solo lectura: la fotografía original nunca se modifica.
/// </summary>
public static class InspectorImagen
{
    public record Dimensiones(int Ancho, int Alto, string Formato);

    public static Dimensiones? Leer(string ruta)
    {
        try
        {
            using var fs = File.OpenRead(ruta);
            var buf = new byte[(int)Math.Min(fs.Length, 512 * 1024)];
            var n = fs.ReadAtLeast(buf, buf.Length, throwOnEndOfStream: false);
            return Leer(buf.AsSpan(0, n));
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    public static Dimensiones? Leer(ReadOnlySpan<byte> b)
    {
        var d = AlmacenImagenes.Extension(b) switch
        {
            ".png" when b.Length >= 24 => new Dimensiones(Be32(b[16..]), Be32(b[20..]), "PNG"),
            ".gif" when b.Length >= 10 => new Dimensiones(b[6] | b[7] << 8, b[8] | b[9] << 8, "GIF"),
            ".webp" => Webp(b),
            ".jpg" => Jpeg(b),
            _ => null,
        };
        return d is { Ancho: > 0, Alto: > 0 } ? d : null;
    }

    private static int Be32(ReadOnlySpan<byte> b) => b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3];
    private static int Be16(ReadOnlySpan<byte> b) => b[0] << 8 | b[1];

    private static Dimensiones? Jpeg(ReadOnlySpan<byte> b)
    {
        var i = 2;
        while (i + 9 < b.Length)
        {
            if (b[i] != 0xFF) { i++; continue; }
            var m = b[i + 1];
            if (m is 0xFF) { i++; continue; }
            if (m is 0xD8 or 0x01 or >= 0xD0 and <= 0xD7) { i += 2; continue; }
            var largo = Be16(b[(i + 2)..]);
            // SOF0..SOF15 (excepto DHT C4, JPG C8 y DAC CC): alto y ancho de la imagen.
            if (m is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
                return new Dimensiones(Be16(b[(i + 7)..]), Be16(b[(i + 5)..]), "JPG");
            if (largo < 2) return null;
            i += 2 + largo;
        }
        return null;
    }

    private static Dimensiones? Webp(ReadOnlySpan<byte> b)
    {
        if (b.Length < 30) return null;
        var tipo = System.Text.Encoding.ASCII.GetString(b[12..16]);
        return tipo switch
        {
            "VP8 " => new Dimensiones((b[26] | b[27] << 8) & 0x3FFF, (b[28] | b[29] << 8) & 0x3FFF, "WEBP"),
            "VP8L" => new Dimensiones(1 + ((b[22] << 8 | b[21]) & 0x3FFF), 1 + ((b[24] << 10 | b[23] << 2 | b[22] >> 6) & 0x3FFF), "WEBP"),
            "VP8X" => new Dimensiones(1 + (b[24] | b[25] << 8 | b[26] << 16), 1 + (b[27] | b[28] << 8 | b[29] << 16), "WEBP"),
            _ => null,
        };
    }
}
