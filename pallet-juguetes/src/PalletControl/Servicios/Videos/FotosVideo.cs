using PalletControl.Models;

namespace PalletControl.Servicios.Videos;

/// <summary>
/// Recuperación de fotografías para los videos. Las fotos están en la tabla producto_imagenes (columna Archivo = nombre del
/// archivo) y los archivos en datos/imagenes (servicio <see cref="AlmacenImagenes"/>). Solo se usan las fotos originales:
/// se valida que el archivo exista y que su contenido sea realmente una imagen admitida.
/// </summary>
public class FotosVideo(AlmacenImagenes almacen)
{
    private readonly Dictionary<string, (DateTime Fecha, long Bytes, bool Valida)> cache = [];
    private readonly object candado = new();

    /// <summary>Ruta física de un archivo de datos/imagenes, o null si el nombre no es seguro o el archivo no existe.</summary>
    public string? Ruta(string archivo)
    {
        if (string.IsNullOrWhiteSpace(archivo) || archivo != Path.GetFileName(archivo) || archivo.Contains("..")) return null;
        var ruta = Path.Combine(almacen.Carpeta, archivo);
        return File.Exists(ruta) ? ruta : null;
    }

    /// <summary>true si el archivo existe, no está vacío y su contenido es JPG, PNG, GIF o WEBP.</summary>
    public bool EsValida(string archivo)
    {
        var ruta = Ruta(archivo);
        if (ruta is null) return false;
        var info = new FileInfo(ruta);
        lock (candado)
        {
            if (cache.TryGetValue(archivo, out var c) && c.Fecha == info.LastWriteTimeUtc && c.Bytes == info.Length) return c.Valida;
        }
        var valida = false;
        if (info.Length > 0)
        {
            try
            {
                Span<byte> cabecera = stackalloc byte[12];
                using var fs = File.OpenRead(ruta);
                var n = fs.Read(cabecera);
                valida = AlmacenImagenes.Extension(cabecera[..n]) is not null;
            }
            catch (IOException) { valida = false; }
        }
        lock (candado) cache[archivo] = (info.LastWriteTimeUtc, info.Length, valida);
        return valida;
    }

    /// <summary>
    /// Foto principal y adicionales válidas de un juguete. La principal es la marcada como Principal; si su archivo no es válido,
    /// se usa la siguiente foto original válida (por fecha de alta). Nunca se generan imágenes sustitutas.
    /// </summary>
    public (FotoVideo? Principal, List<FotoVideo> Adicionales) Resolver(IEnumerable<ProductoImagen> imagenes)
    {
        var validas = imagenes
            .OrderByDescending(i => i.Principal).ThenBy(i => i.CreadoUtc)
            .Where(i => EsValida(i.Archivo))
            .Select(i => new FotoVideo(i.Id, i.Archivo, i.Principal, i.Origen))
            .ToList();
        return validas.Count == 0 ? (null, []) : (validas[0], validas.Skip(1).ToList());
    }
}
