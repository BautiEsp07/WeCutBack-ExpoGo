using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeCutBack.Api.Services;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Controllers;

[Route("api")]
public class CatalogoController(ICatalogoService service) : ApiController
{
    [HttpGet("servicios")] public Task<List<ServicioDto>> Servicios(bool todos = false) => service.ServiciosAsync(todos && Admin);
    [Authorize(Roles = "Administrador"), HttpPost("servicios")] public Task<int> Servicio(ServicioDto dto) => service.ServicioAsync(0, dto);
    [Authorize(Roles = "Administrador"), HttpPut("servicios/{id:int}")] public Task<int> Servicio(int id, ServicioDto dto) => service.ServicioAsync(id, dto);
    [HttpGet("productos")] public Task<List<ProductoDto>> Productos(bool todos = false) => service.ProductosAsync(todos && Admin);
    [HttpGet("productos/{id:int}")] public async Task<ProductoDto> Producto(int id) => (await service.ProductosAsync(false)).SingleOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException();
    [Authorize(Roles = "Administrador"), HttpPost("productos")] public Task<int> Producto(ProductoDto dto) => service.ProductoAsync(0, dto);
    [Authorize(Roles = "Administrador"), HttpPut("productos/{id:int}")] public Task<int> Producto(int id, ProductoDto dto) => service.ProductoAsync(id, dto);
    [HttpGet("imagenes-inicio")] public Task<List<ImagenDto>> Imagenes(bool todos = false) => service.ImagenesAsync(todos && Admin);
    [Authorize(Roles = "Administrador"), HttpPost("imagenes-inicio")] public Task<int> Imagen(ImagenDto dto) => service.ImagenAsync(0, dto);
    [Authorize(Roles = "Administrador"), HttpPut("imagenes-inicio/{id:int}")] public Task<int> Imagen(int id, ImagenDto dto) => service.ImagenAsync(id, dto);
}
