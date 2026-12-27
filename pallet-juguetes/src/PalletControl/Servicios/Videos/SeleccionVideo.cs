namespace PalletControl.Servicios.Videos;

/// <summary>
/// Servicio de selección: aplica la modalidad (general, categoría, seleccionados, ofertas, novedades), los filtros
/// y el orden sobre el catálogo consultado de la BD. Trabaja siempre con los ids reales de productos.
/// </summary>
public static class SeleccionVideo
{
    public static readonly string[] Ordenes = ["manual", "nombre", "precio_asc", "precio_desc", "recientes", "disponibles"];

    public static ResultadoSeleccion Seleccionar(IReadOnlyList<ProductoVideo> catalogo, SolicitudSeleccion s, ConfiguracionVideo cfg)
    {
        var modalidad = (s.Modalidad ?? Modalidades.General).Trim().ToLowerInvariant();
        if (!Modalidades.Todas.Contains(modalidad)) throw new ErrorNegocio("Modalidad de video no válida.");
        var orden = string.IsNullOrWhiteSpace(s.Orden) ? (modalidad == Modalidades.Novedades ? "recientes" : modalidad == Modalidades.Seleccion ? "manual" : "nombre") : s.Orden;
        if (!Ordenes.Contains(orden)) throw new ErrorNegocio("Orden no válido.");
        var avisos = new List<string>();
        var descartados = new List<Descartado>();

        // Motivos que excluyen siempre; «agotado» solo si se pide excluirlos (predeterminado).
        bool Apto(ProductoVideo p) => p.Motivos.All(m => m == MotivosExclusion.Agotado && !s.ExcluirAgotados);
        IReadOnlyList<string> Bloqueos(ProductoVideo p) => p.Motivos.Where(m => m != MotivosExclusion.Agotado || s.ExcluirAgotados).ToList();

        IEnumerable<ProductoVideo> candidatos;
        switch (modalidad)
        {
            case Modalidades.Categoria:
                if (string.IsNullOrWhiteSpace(s.Categoria)) throw new ErrorNegocio("Elige una categoría.");
                candidatos = catalogo.Where(p => string.Equals(p.Categoria, s.Categoria.Trim(), StringComparison.OrdinalIgnoreCase));
                break;
            case Modalidades.Seleccion:
                var ids = (s.Ids ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
                if (ids.Count == 0) throw new ErrorNegocio("Selecciona al menos un juguete.");
                var porId = catalogo.ToDictionary(p => p.Id);
                var faltan = ids.Where(id => !porId.ContainsKey(id)).ToList();
                if (faltan.Count > 0) avisos.Add($"{faltan.Count} juguete(s) seleccionado(s) ya no existen en la base de datos.");
                candidatos = ids.Where(porId.ContainsKey).Select(id => porId[id]);
                break;
            case Modalidades.Ofertas:
                // Solo con información de precio en la BD: promoción vigente (promocional + anterior) o precio de tiendas mayor.
                candidatos = catalogo.Where(p => p.TienePromocion || (cfg.MostrarPrecioTiendas && p.PrecioTiendas is not null));
                break;
            case Modalidades.Novedades:
                var dias = Math.Clamp(s.DiasNovedades ?? 30, 1, 365);
                var desde = DateOnly.FromDateTime(DateTime.Now).AddDays(-dias);
                candidatos = catalogo.Where(p => p.FechaAlta >= desde);
                break;
            default:
                candidatos = catalogo;
                break;
        }

        if (s.SoloDestacados) candidatos = candidatos.Where(p => p.Destacado);

        var lista = new List<ProductoVideo>();
        foreach (var p in candidatos)
        {
            if (Apto(p)) lista.Add(p);
            else descartados.Add(new Descartado(p.Id, p.Nombre, Bloqueos(p).Select(MotivosExclusion.Texto).ToList()));
        }

        lista = orden switch
        {
            "nombre" => lista.OrderBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList(),
            "precio_asc" => lista.OrderBy(p => p.PrecioAnunciado).ThenBy(p => p.Nombre).ToList(),
            "precio_desc" => lista.OrderByDescending(p => p.PrecioAnunciado).ThenBy(p => p.Nombre).ToList(),
            "recientes" => lista.OrderByDescending(p => p.FechaAlta).ThenByDescending(p => p.CreadoUtc).ToList(),
            "disponibles" => lista.OrderByDescending(p => p.Disponibles).ThenBy(p => p.Nombre).ToList(),
            _ => lista, // manual: el orden recibido (o el del catálogo)
        };

        var limite = Math.Clamp(s.Limite ?? cfg.MaxProductos, 1, Math.Max(1, cfg.MaxProductos));
        if (lista.Count > limite)
        {
            avisos.Add($"Se usarán los primeros {limite} de {lista.Count} juguetes (límite por video).");
            lista = lista.Take(limite).ToList();
        }
        if (lista.Count == 0) avisos.Add("Ningún juguete cumple las condiciones: con foto válida, precio de venta, activo y disponible.");
        return new ResultadoSeleccion(modalidad, lista, descartados, avisos);
    }
}
