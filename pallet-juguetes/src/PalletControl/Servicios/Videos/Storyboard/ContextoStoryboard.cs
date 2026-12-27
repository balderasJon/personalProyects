namespace PalletControl.Servicios.Videos.Storyboard;

/// <summary>
/// Arma el contexto de validación con datos reales: productos aptos (con foto válida, precio, activos y disponibles)
/// consultados en la BD en ese momento, sus fotos originales y los canales de contacto configurados.
/// </summary>
public static class ContextoStoryboard
{
    public static async Task<(ContextoValidacion Contexto, List<string> NoAptos)> CrearAsync(
        CatalogoVideo catalogo, ConfiguracionVideo cfg, IEnumerable<string> productoIds, CancellationToken ct = default) =>
        await CrearAsync(await catalogo.ConsultarAsync(cfg, ct), cfg, productoIds);

    /// <summary>Igual, con los productos ya consultados (evita consultar la BD dos veces en la misma solicitud).</summary>
    public static Task<(ContextoValidacion Contexto, List<string> NoAptos)> CrearAsync(
        IEnumerable<ProductoVideo> consultados, ConfiguracionVideo cfg, IEnumerable<string> productoIds)
    {
        var ids = productoIds.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        var todos = consultados.ToDictionary(p => p.Id);
        var productos = new Dictionary<string, ProductoContexto>();
        var noAptos = new List<string>();
        foreach (var id in ids)
        {
            if (!todos.TryGetValue(id, out var p) || p.Motivos.Count > 0 || p.FotoPrincipal is null) { noAptos.Add(id); continue; }
            var fotos = new HashSet<string> { p.FotoPrincipal.Id };
            foreach (var f in p.FotosAdicionales) fotos.Add(f.Id);
            productos[id] = new ProductoContexto(p.Id, p.Nombre, p.Descripcion, p.Categoria, p.PrecioAnunciado,
                p.TienePromocion || (cfg.MostrarPrecioTiendas && p.PrecioTiendas is not null), fotos, p.FotoPrincipal.Id, p.Marca);
        }
        return Task.FromResult((new ContextoValidacion(productos, Canales(cfg)), noAptos));
    }

    public static HashSet<string> Canales(ConfiguracionVideo cfg)
    {
        var c = new HashSet<string>();
        if (!string.IsNullOrWhiteSpace(cfg.WhatsApp)) c.Add("whatsapp");
        if (!string.IsNullOrWhiteSpace(cfg.Telefono)) c.Add("telefono");
        return c;
    }
}
