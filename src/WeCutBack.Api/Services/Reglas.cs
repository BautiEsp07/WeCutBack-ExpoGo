namespace WeCutBack.Api.Services;

public class ConflictoException(string mensaje) : Exception(mensaje);
public static class Reglas
{
    public static DateTime Ahora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Montevideo"));
    public static void Validar(bool condicion, string mensaje) { if (!condicion) throw new ArgumentException(mensaje); }
    public static void Duracion(int valor, int max = 480) => Validar(valor >= 5 && valor <= max && valor % 5 == 0, "La duración o intervalo debe ser múltiplo de 5 y estar dentro del rango permitido.");
    public static void Url(string? valor) => Validar(string.IsNullOrEmpty(valor) || valor.StartsWith("/uploads/") || valor.StartsWith("/images/") || (Uri.TryCreate(valor, UriKind.Absolute, out var u) && u.Scheme == "https"), "Utilice una imagen cargada o una URL HTTPS.");
}
