using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Storage;
namespace WeCutBack.Api.Repositories;

public interface IRepository
{
    Task<List<T>> ListarAsync<T>(Expression<Func<T, bool>>? filtro = null) where T : class;
    Task<T> ObtenerAsync<T>(int id) where T : class;
    void Agregar<T>(T item) where T : class;
    void Eliminar<T>(T item) where T : class;
    Task GuardarAsync();
    Task<IDbContextTransaction> TransaccionAsync();
    Task BloquearAsync(string recurso);
}
