using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WeCutBack.Api.Data;
namespace WeCutBack.Api.Repositories;

public class Repository(AppDbContext db) : IRepository
{
    public Task<List<T>> ListarAsync<T>(Expression<Func<T, bool>>? filtro = null) where T : class =>
    (filtro is null ? db.Set<T>() : db.Set<T>().Where(filtro)).ToListAsync();
    public async Task<T> ObtenerAsync<T>(int id) where T : class => await db.Set<T>().FindAsync(id) ?? throw new KeyNotFoundException("Registro inexistente.");
    public void Agregar<T>(T item) where T : class => db.Add(item);
    public void Eliminar<T>(T item) where T : class => db.Remove(item);
    public async Task GuardarAsync() => await db.SaveChangesAsync();
    public Task<IDbContextTransaction> TransaccionAsync() => db.Database.BeginTransactionAsync();
    public async Task BloquearAsync(string recurso)
    {
        // El bloqueo pertenece a la transacción SQL: funciona también con varias instancias de la API.
        await db.Database.ExecuteSqlInterpolatedAsync($@"DECLARE @r int;
 EXEC @r=sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
 IF @r<0 THROW 51000, 'No se pudo obtener el bloqueo. Reintente.', 1;");
    }
}
