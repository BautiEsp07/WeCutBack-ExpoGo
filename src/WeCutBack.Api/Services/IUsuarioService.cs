using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public interface IUsuarioService
{
    Task<List<UsuarioDto>> ListarAsync();
    Task<SesionDto> LoginAsync(LoginDto dto);
    Task<UsuarioDto> RegistrarAsync(RegistroDto dto);
    Task<UsuarioDto> PerfilAsync(int id);
    Task<UsuarioDto> ActualizarAsync(int id, PerfilDto dto);
}
