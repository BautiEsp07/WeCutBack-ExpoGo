using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public interface ITurnoService
{
    Task<DisponibilidadDto> DisponibilidadAsync(int barberoId, DateTime fecha, int[] servicios);
    Task<TurnoDto> CrearAsync(int usuarioId, bool admin, CrearTurnoDto dto);
    Task<List<TurnoDto>> ListarAsync(int usuarioId, bool admin, int? barberoId, DateTime? fecha);
    Task EstadoAsync(int id, int usuarioId, bool admin, string estado);
}
