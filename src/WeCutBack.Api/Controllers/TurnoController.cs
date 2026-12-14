using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeCutBack.Api.Services;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Controllers;

[Authorize, Route("api/turnos")]
public class TurnoController(ITurnoService service) : ApiController
{
    [HttpGet("disponibilidad")] public Task<DisponibilidadDto> Disponibilidad(int barberoId, DateTime fecha, [FromQuery] int[] servicios) => service.DisponibilidadAsync(barberoId, fecha, servicios);
    [HttpPost] public Task<TurnoDto> Crear(CrearTurnoDto dto) => service.CrearAsync(Actor, Admin, dto);
    [HttpGet] public Task<List<TurnoDto>> Listar(int? barberoId, DateTime? fecha) => service.ListarAsync(Actor, Admin, barberoId, fecha);
    [HttpPut("{id:int}/estado")] public async Task<IActionResult> Estado(int id, EstadoDto dto) { await service.EstadoAsync(id, Actor, Admin, dto.Estado); return NoContent(); }
}
