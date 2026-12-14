using WeCutBack.Api.Models;
using WeCutBack.Api.Repositories;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public class CatalogoService(IRepository repo) : ICatalogoService
{
    public async Task<List<ServicioDto>> ServiciosAsync(bool todos) => (await repo.ListarAsync<Servicio>(x => todos || x.Activo)).Select(x => new ServicioDto { Id = x.Id, Nombre = x.Nombre, Descripcion = x.Descripcion, Precio = x.Precio, DuracionMinutos = x.DuracionMinutos, Activo = x.Activo }).ToList();
    public async Task<int> ServicioAsync(int id, ServicioDto d)
    {
        Reglas.Duracion(d.DuracionMinutos); await using var tx = await repo.TransaccionAsync(); await repo.BloquearAsync("WeCutBack:CatalogoServicios");
        var e = id == 0 ? new Servicio() : await repo.ObtenerAsync<Servicio>(id); if (id == 0) repo.Agregar(e);
        e.Nombre = d.Nombre.Trim(); e.Descripcion = d.Descripcion; e.Precio = d.Precio; e.DuracionMinutos = d.DuracionMinutos; e.Activo = d.Activo;
        await repo.GuardarAsync(); await tx.CommitAsync(); return e.Id;
    }
    public async Task<List<ProductoDto>> ProductosAsync(bool todos) => (await repo.ListarAsync<Producto>(x => todos || x.Activo)).Select(x => new ProductoDto { Id = x.Id, Nombre = x.Nombre, Descripcion = x.Descripcion, Precio = x.Precio, Stock = x.Stock, ImagenUrl = x.ImagenUrl, Activo = x.Activo }).ToList();
    public async Task<int> ProductoAsync(int id, ProductoDto d)
    {
        Reglas.Url(d.ImagenUrl); await using var tx = await repo.TransaccionAsync(); await repo.BloquearAsync("WeCutBack:Stock");
        var e = id == 0 ? new Producto() : await repo.ObtenerAsync<Producto>(id); if (id == 0) repo.Agregar(e);
        e.Nombre = d.Nombre.Trim(); e.Descripcion = d.Descripcion; e.Precio = d.Precio; e.Stock = d.Stock; e.ImagenUrl = d.ImagenUrl; e.Activo = d.Activo;
        await repo.GuardarAsync(); await tx.CommitAsync(); return e.Id;
    }
    public async Task<List<ImagenDto>> ImagenesAsync(bool todos) => (await repo.ListarAsync<ImagenInicio>(x => todos || x.Activo)).OrderBy(x => x.Orden).Select(x => new ImagenDto { Id = x.Id, ImagenUrl = x.ImagenUrl, TextoAlternativo = x.TextoAlternativo, Orden = x.Orden, Activo = x.Activo }).ToList();
    public async Task<int> ImagenAsync(int id, ImagenDto d)
    {
        Reglas.Url(d.ImagenUrl); var e = id == 0 ? new ImagenInicio() : await repo.ObtenerAsync<ImagenInicio>(id); if (id == 0) repo.Agregar(e);
        e.ImagenUrl = d.ImagenUrl; e.TextoAlternativo = d.TextoAlternativo; e.Orden = d.Orden; e.Activo = d.Activo; await repo.GuardarAsync(); return e.Id;
    }
}
