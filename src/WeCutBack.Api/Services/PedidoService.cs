using WeCutBack.Api.Models;
using WeCutBack.Api.Repositories;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public class PedidoService(IRepository repo) : IPedidoService
{
    public async Task<PedidoDto> CrearAsync(int usuarioId, CrearPedidoDto dto)
    {
        Reglas.Validar(dto.Lineas.Count > 0 && dto.Lineas.Count <= 100 && dto.Lineas.Select(x => x.ProductoId).Distinct().Count() == dto.Lineas.Count, "Carrito vacío o con productos repetidos.");
        await using var tx = await repo.TransaccionAsync();
        // Compras, edición administrativa y cancelaciones comparten este bloqueo.
        // Se serializan las escrituras de stock para evitar ventas excesivas y dobles devoluciones.
        await repo.BloquearAsync("WeCutBack:Stock");
        var detalles = new List<PedidoDetalle>();
        foreach (var l in dto.Lineas.OrderBy(x => x.ProductoId))
        {
            var producto = await repo.ObtenerAsync<Producto>(l.ProductoId);
            if (!producto.Activo || l.Cantidad < 1 || producto.Stock < l.Cantidad) throw new ConflictoException("Stock insuficiente para " + producto.Nombre + ". No se creó el pedido.");
            producto.Stock -= l.Cantidad;
            detalles.Add(new() { ProductoId = producto.Id, NombreProducto = producto.Nombre, Cantidad = l.Cantidad, PrecioUnitario = producto.Precio });
        }
        var p = new Pedido { UsuarioId = usuarioId, Total = detalles.Sum(x => x.PrecioUnitario * x.Cantidad) };
        repo.Agregar(p); await repo.GuardarAsync();
        foreach (var d in detalles) { d.PedidoId = p.Id; repo.Agregar(d); }
        await repo.GuardarAsync(); await tx.CommitAsync(); return await MapearAsync(p);
    }
    public async Task<List<PedidoDto>> ListarAsync(int usuarioId, bool todos)
    {
        var lista = new List<PedidoDto>(); foreach (var p in (await repo.ListarAsync<Pedido>(x => todos || x.UsuarioId == usuarioId)).OrderByDescending(x => x.FechaUtc)) lista.Add(await MapearAsync(p)); return lista;
    }
    public async Task EstadoAsync(int id, string estado)
    {
        Reglas.Validar(estado is "Cancelado" or "Entregado", "Estado inválido.");
        await using var tx = await repo.TransaccionAsync(); await repo.BloquearAsync("WeCutBack:Stock");
        var p = await repo.ObtenerAsync<Pedido>(id);
        if (p.Estado == estado) return;
        if (p.Estado != "PendienteDePago") throw new ConflictoException("El pedido ya fue resuelto.");
        if (estado == "Cancelado") foreach (var d in await repo.ListarAsync<PedidoDetalle>(x => x.PedidoId == id)) { var producto = await repo.ObtenerAsync<Producto>(d.ProductoId); producto.Stock = checked(producto.Stock + d.Cantidad); }
        p.Estado = estado; await repo.GuardarAsync(); await tx.CommitAsync();
    }
    private async Task<PedidoDto> MapearAsync(Pedido p) => new(p.Id, p.UsuarioId, p.FechaUtc, p.Estado, p.Total, (await repo.ListarAsync<PedidoDetalle>(x => x.PedidoId == p.Id)).Select(x => new DetallePedidoDto(x.ProductoId, x.NombreProducto, x.Cantidad, x.PrecioUnitario)).ToList());
}
