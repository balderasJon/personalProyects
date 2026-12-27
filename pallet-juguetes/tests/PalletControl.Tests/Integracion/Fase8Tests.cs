using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PalletControl.Data;
using PalletControl.Servicios;
using Xunit;

namespace PalletControl.Tests.Integracion;

/// <summary>Fase 8: existencias del catálogo de videos en una sola consulta, idénticas a la regla de venta.</summary>
public class Fase8Tests : IClassFixture<SinLoginFactory>
{
    private readonly SinLoginFactory f;
    public Fase8Tests(SinLoginFactory f) => this.f = f;

    private static async Task<string> Juguete(HttpClient c, string codigo, int piezas)
    {
        var pal = (await (await c.PostAsJsonAsync("/api/pallets", new { nombre = "F8 " + codigo, moneda = "MXN", costoOriginal = 100m * piezas, tipoCambio = 1m, fechaCompra = "2026-11-01" })).Json(201)).Str("id");
        return (await (await c.PostAsJsonAsync("/api/productos", new { codigo, nombre = "Juguete " + codigo, categoria = "Figuras", cantidad = piezas, palletId = pal, precioObjetivo = 199m })).Json(201)).Str("id");
    }

    private static async Task<string> Vender(HttpClient c, string prod, int cantidad, string estado = "pagado") =>
        (await (await c.PostAsJsonAsync("/api/ventas", new { productoId = prod, cantidad, precio = 199m, estado, fecha = "2026-11-18", canal = "Conocidos" })).Json(201))
            .GetProperty("venta").Str("id");

    [Fact]
    public async Task Existencias_EnUnaConsulta_IgualesALaReglaDeVenta()
    {
        var c = f.CreateClient();
        var sinMovimiento = await Juguete(c, "F8-0", 2);
        var vendido = await Juguete(c, "F8-1", 3);
        await Vender(c, vendido, 1, "entregado");
        var devuelto = await Juguete(c, "F8-2", 3);                    // devolución dañada: la pieza pasa a un lote no vendible
        var v = await Vender(c, devuelto, 2, "entregado");
        await (await c.PostAsJsonAsync($"/api/ventas/{v}/devolucion", new { cantidad = 1, condicionDestino = "danado", montoReembolsado = 199m, fecha = "2026-11-20", motivo = "Rota" })).Json();
        var cancelado = await Juguete(c, "F8-3", 2);                   // cancelación: las piezas regresan
        var vc = await Vender(c, cancelado, 2);
        await (await c.PostAsJsonAsync($"/api/ventas/{vc}/cancelar", new { motivo = "Prueba" })).Json();
        var apartado = await Juguete(c, "F8-4", 1);                    // apartado: ya no está disponible
        await Vender(c, apartado, 1, "apartado");

        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ids = new[] { sinMovimiento, vendido, devuelto, cancelado, apartado };
        var juntos = await Ventas.DisponibleVentaPorProductoAsync(db, ids);
        foreach (var id in ids) Assert.Equal(await Ventas.DisponibleVentaAsync(db, id), juntos[id]);
        Assert.Equal([2, 2, 1, 2, 0], ids.Select(id => juntos[id]));

        // El catálogo de videos usa ese cálculo: el apartado queda fuera por agotado.
        var prods = (await (await c.GetAsync("/api/videos/productos")).Json()).GetProperty("productos").EnumerateArray().ToList();
        Assert.Equal(1, prods.Single(p => p.Str("id") == devuelto).GetProperty("disponibles").GetInt32());
        Assert.False(prods.Single(p => p.Str("id") == apartado).GetProperty("apto").GetBoolean());
    }
}
