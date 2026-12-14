using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeCutBack.Api.Services;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Controllers;

[Route("api/barberos")]
public class BarberoController(IBarberoService service) : ApiController
{
    [HttpGet] public Task<List<BarberoDto>> Listar(bool todos = false) => service.ListarAsync(todos && Admin);
    [Authorize(Roles = "Barbero,Administrador"), HttpGet("{id:int}/horarios")] public Task<List<HorarioDto>> Horarios(int id) => service.HorariosAsync(id, Actor, Admin);
    [Authorize(Roles = "Barbero,Administrador"), HttpPut("{id:int}/horarios")] public async Task<IActionResult> Horarios(int id, List<HorarioDto> dto) { await service.GuardarHorariosAsync(id, Actor, Admin, dto); return NoContent(); }
    [Authorize(Roles = "Barbero,Administrador"), HttpGet("{id:int}/excepciones")] public Task<List<DateOnly>> Excepciones(int id) => service.ExcepcionesAsync(id, Actor, Admin);
    [Authorize(Roles = "Barbero,Administrador"), HttpPut("{id:int}/excepciones")] public async Task<IActionResult> Excepciones(int id, List<DateOnly> fechas) { await service.GuardarExcepcionesAsync(id, Actor, Admin, fechas); return NoContent(); }
    [Authorize(Roles = "Barbero,Administrador"), HttpPut("{id:int}/configuracion")] public async Task<IActionResult> Configuracion(int id, ConfiguracionDto dto) { await service.ConfigurarAsync(id, Actor, Admin, dto); return NoContent(); }
    [Authorize(Roles = "Administrador"), HttpPost] public Task<int> Crear(GuardarBarberoDto dto) => service.GuardarAsync(0, dto);
    [Authorize(Roles = "Administrador"), HttpPut("{id:int}")] public Task<int> Guardar(int id, GuardarBarberoDto dto) => service.GuardarAsync(id, dto);
}
