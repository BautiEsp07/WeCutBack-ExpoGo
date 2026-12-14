using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public interface ICatalogoService
{
    Task<List<ServicioDto>> ServiciosAsync(bool todos);
    Task<int> ServicioAsync(int id, ServicioDto dto);
    Task<List<ProductoDto>> ProductosAsync(bool todos);
    Task<int> ProductoAsync(int id, ProductoDto dto);
    Task<List<ImagenDto>> ImagenesAsync(bool todos);
    Task<int> ImagenAsync(int id, ImagenDto dto);
}
