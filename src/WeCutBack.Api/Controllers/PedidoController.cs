using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeCutBack.Api.Services;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Controllers;

[Authorize, Route("api/pedidos")]
public class PedidoController(IPedidoService service) : ApiController
{
    [HttpPost] public Task<PedidoDto> Crear(CrearPedidoDto dto) => service.CrearAsync(Actor, dto);
    [HttpGet] public Task<List<PedidoDto>> Listar(bool todos = false) => service.ListarAsync(Actor, todos && Admin);
    [Authorize(Roles = "Administrador"), HttpPut("{id:int}/estado")] public async Task<IActionResult> Estado(int id, EstadoDto dto) { await service.EstadoAsync(id, dto.Estado); return NoContent(); }
}
