using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using WeCutBack.Api.Models;
using WeCutBack.Api.Repositories;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public class UsuarioService(IRepository repo, IConfiguration config) : IUsuarioService
{
    public async Task<List<UsuarioDto>> ListarAsync()
    {
        var roles = await repo.ListarAsync<Rol>();
        return (await repo.ListarAsync<Usuario>(x => x.Activo)).Select(x => new UsuarioDto(x.Id, x.Nombre, x.Email, roles.Single(r => r.Id == x.RolId).Nombre)).ToList();
    }
    public async Task<SesionDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToUpperInvariant();
        var u = (await repo.ListarAsync<Usuario>(u => u.Email.ToUpper() == email && u.Activo)).SingleOrDefault();
        if (u is null || new PasswordHasher<Usuario>().VerifyHashedPassword(u, u.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Correo o contraseña incorrectos.");
        var info = await PerfilAsync(u.Id);
        var token = new JwtSecurityToken("WeCutBack", "WeCutBack", [
        new Claim(ClaimTypes.NameIdentifier,u.Id.ToString()),new Claim(ClaimTypes.Name,u.Nombre),new Claim(ClaimTypes.Role,info.Rol)],
        expires: DateTime.UtcNow.AddHours(8), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(token), info);
    }
    public async Task<UsuarioDto> RegistrarAsync(RegistroDto dto)
    {
        var email = dto.Email.Trim().ToUpperInvariant();
        if ((await repo.ListarAsync<Usuario>(x => x.Email.ToUpper() == email)).Count > 0) throw new ConflictoException("El correo ya está registrado.");
        var u = new Usuario { Nombre = dto.Nombre.Trim(), Email = dto.Email.Trim(), RolId = 1 };
        Reglas.Validar(u.Nombre.Length > 0, "Indique su nombre.");
        u.PasswordHash = new PasswordHasher<Usuario>().HashPassword(u, dto.Password);
        repo.Agregar(u); await repo.GuardarAsync(); return await PerfilAsync(u.Id);
    }
    public async Task<UsuarioDto> PerfilAsync(int id) { var u = await repo.ObtenerAsync<Usuario>(id); var r = await repo.ObtenerAsync<Rol>(u.RolId); return new(u.Id, u.Nombre, u.Email, r.Nombre); }
    public async Task<UsuarioDto> ActualizarAsync(int id, PerfilDto dto) { Reglas.Validar(!string.IsNullOrWhiteSpace(dto.Nombre), "Indique su nombre."); var u = await repo.ObtenerAsync<Usuario>(id); u.Nombre = dto.Nombre.Trim(); await repo.GuardarAsync(); return await PerfilAsync(id); }
}
