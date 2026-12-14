using System.Text.Json;
using Microsoft.JSInterop;
using WeCutBack.Contracts;
namespace WeCutBack.Web.Services;

public class LineaCarrito { public ProductoDto Producto { get; set; } = new(); public int Cantidad { get; set; } }
public class CarritoService(IJSRuntime js)
{
    public List<LineaCarrito> Lineas { get; private set; } = [];
    public decimal Total => Lineas.Sum(x => x.Producto.Precio * x.Cantidad);
    public async Task Cargar() { var json = await js.InvokeAsync<string?>("localStorage.getItem", "wecutback.carrito"); Lineas = json is null ? [] : JsonSerializer.Deserialize<List<LineaCarrito>>(json) ?? []; }
    public async Task Guardar() => await js.InvokeVoidAsync("localStorage.setItem", "wecutback.carrito", JsonSerializer.Serialize(Lineas));
    public async Task Agregar(ProductoDto p, int cantidad) { await Cargar(); var l = Lineas.SingleOrDefault(x => x.Producto.Id == p.Id); if (cantidad < 1 || cantidad + (l?.Cantidad ?? 0) > p.Stock) throw new ArgumentException("La cantidad supera el stock disponible."); if (l is null) Lineas.Add(new() { Producto = p, Cantidad = cantidad }); else l.Cantidad += cantidad; await Guardar(); }
    public async Task Vaciar() { Lineas.Clear(); await Guardar(); }
}
