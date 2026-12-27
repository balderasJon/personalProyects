using Microsoft.EntityFrameworkCore;
using PalletControl.Data;

namespace PalletControl.Servicios.Videos;

/// <summary>
/// Servicio de consulta de productos para los videos. Lee la BD existente (EF Core, solo lectura) en cada llamada,
/// así cada video usa la información vigente. Reglas:
///   · precio de venta = productos.PrecioObjetivo (> 0);
///   · activo = productos.EstadoComercial distinto de «retirado» (los juguetes eliminados se borran de la tabla);
///   · disponibles = piezas vendibles según <see cref="Ventas.DisponibleVentaAsync"/> (la misma regla que usa la app al vender);
///   · foto = producto_imagenes con archivo válido en datos/imagenes (<see cref="FotosVideo"/>).
/// </summary>
public class CatalogoVideo(AppDbContext db, FotosVideo fotos, ILogger<CatalogoVideo> log)
{
    public const string SinCategoria = "Sin categoría";

    public async Task<List<ProductoVideo>> ConsultarAsync(ConfiguracionVideo cfg, CancellationToken ct = default)
    {
        var inicio = DateTime.UtcNow;
        var productos = await db.Productos.AsNoTracking().OrderBy(p => p.Nombre).ToListAsync(ct);
        var imagenes = (await db.Imagenes.AsNoTracking().ToListAsync(ct)).ToLookup(i => i.ProductoId);
        var promociones = await PromocionesAsync(cfg.PlataformaPrecios, ct);
        var destacados = cfg.Destacados.ToHashSet();
        var existencias = await Ventas.DisponibleVentaPorProductoAsync(db, productos.Select(p => p.Id).ToList()); // una sola consulta, no una por juguete

        var lista = new List<ProductoVideo>(productos.Count);
        foreach (var p in productos)
        {
            var (principal, adicionales) = fotos.Resolver(imagenes[p.Id]);
            var disponibles = existencias.GetValueOrDefault(p.Id);
            var motivos = new List<string>();
            if (p.EstadoComercial == "retirado") motivos.Add(MotivosExclusion.Retirado);
            if (p.PrecioObjetivo <= 0) motivos.Add(MotivosExclusion.SinPrecio);
            if (principal is null) motivos.Add(MotivosExclusion.SinFoto);
            if (disponibles <= 0) motivos.Add(MotivosExclusion.Agotado);

            decimal? promo = null, anterior = null;
            if (promociones.TryGetValue(p.Id, out var pr)) { promo = pr.Promocional; anterior = pr.Anterior; }
            decimal? tiendas = p.PrecioMexico > p.PrecioObjetivo && p.PrecioObjetivo > 0 ? p.PrecioMexico : null;

            lista.Add(new ProductoVideo(
                p.Id, p.Codigo, p.Nombre.Trim(),
                !string.IsNullOrWhiteSpace(p.DescripcionComercial) ? p.DescripcionComercial.Trim() : p.Caracteristicas.Trim(),
                string.IsNullOrWhiteSpace(p.Categoria) ? SinCategoria : p.Categoria.Trim(),
                p.Marca.Trim(),
                p.PrecioObjetivo, promo, anterior, tiendas,
                principal, adicionales, disponibles, p.EstadoComercial, p.FechaIngreso, p.CreadoUtc,
                destacados.Contains(p.Id), motivos));
        }
        log.LogInformation("Videos: {Total} juguetes consultados ({Aptos} aptos) en {Ms} ms",
            lista.Count, lista.Count(x => x.Motivos.Count == 0), (DateTime.UtcNow - inicio).TotalMilliseconds);
        return lista;
    }

    /// <summary>
    /// Precio promocional vigente (precios_producto) de la plataforma configurada: solo cuando es menor que el sugerido,
    /// que se muestra como precio anterior. Sin plataforma configurada no se usa ninguno.
    /// </summary>
    private async Task<Dictionary<string, (decimal Promocional, decimal Anterior)>> PromocionesAsync(string codigoPlataforma, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(codigoPlataforma)) return [];
        var plataforma = await db.Plataformas.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigoPlataforma, ct);
        if (plataforma is null) return [];
        var vigentes = await db.PreciosProducto.AsNoTracking()
            .Where(x => x.Vigente && x.PlataformaId == plataforma.Id && x.Promocional > 0)
            .ToListAsync(ct);
        return vigentes
            .Where(x => x.Promocional < x.Sugerido)
            .GroupBy(x => x.ProductoId)
            .ToDictionary(g => g.Key, g => { var x = g.OrderByDescending(y => y.CreadoUtc).First(); return (x.Promocional, x.Sugerido); });
    }
}
