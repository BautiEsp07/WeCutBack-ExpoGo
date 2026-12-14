using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public interface IPedidoService
{
    Task<PedidoDto> CrearAsync(int usuarioId, CrearPedidoDto dto);
    Task<List<PedidoDto>> ListarAsync(int usuarioId, bool todos);
    Task EstadoAsync(int id, string estado);
}
