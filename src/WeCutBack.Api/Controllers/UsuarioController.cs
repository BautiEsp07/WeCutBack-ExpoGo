using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeCutBack.Api.Services;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Controllers;

[Route("api/auth")]
public class UsuarioController(IUsuarioService service) : ApiController
{
    [Authorize(Roles = "Administrador"), HttpGet("usuarios")] public Task<List<UsuarioDto>> Usuarios() => service.ListarAsync();
    [HttpPost("login")] public Task<SesionDto> Login(LoginDto dto) => service.LoginAsync(dto);
    [HttpPost("registro")] public Task<UsuarioDto> Registro(RegistroDto dto) => service.RegistrarAsync(dto);
    [Authorize, HttpGet("perfil")] public Task<UsuarioDto> Perfil() => service.PerfilAsync(Actor);
    [Authorize, HttpPut("perfil")] public Task<UsuarioDto> Perfil(PerfilDto dto) => service.ActualizarAsync(Actor, dto);
}
