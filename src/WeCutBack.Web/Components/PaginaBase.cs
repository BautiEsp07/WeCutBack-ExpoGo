using Microsoft.AspNetCore.Components;
namespace WeCutBack.Web.Components;

public class PaginaBase : ComponentBase
{
    protected string? Error;
    protected string? Mensaje;
    protected bool Ocupado;
    protected async Task Ejecutar(Func<Task> accion) { if (Ocupado) return; Ocupado = true; Error = null; Mensaje = null; try { await accion(); } catch (Exception ex) { Error = ex is HttpRequestException or ArgumentException ? ex.Message : "No se pudo conectar. Verifique que la API esté en ejecución."; } finally { Ocupado = false; } }
}
