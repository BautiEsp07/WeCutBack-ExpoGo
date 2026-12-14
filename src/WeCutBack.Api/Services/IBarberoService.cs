using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public interface IBarberoService
{
    Task<List<BarberoDto>> ListarAsync(bool todos);
    Task<List<HorarioDto>> HorariosAsync(int id, int actor, bool admin);
    Task GuardarHorariosAsync(int id, int actor, bool admin, List<HorarioDto> horarios);
    Task<List<DateOnly>> ExcepcionesAsync(int id, int actor, bool admin);
    Task GuardarExcepcionesAsync(int id, int actor, bool admin, List<DateOnly> fechas);
    Task ConfigurarAsync(int id, int actor, bool admin, ConfiguracionDto dto);
    Task<int> GuardarAsync(int id, GuardarBarberoDto dto);
}
