using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;
using WeCutBack.Web.Authentication;
namespace WeCutBack.Web.Services;

public class ApiService(HttpClient http, Sesion sesion)
{
    public string Imagen(string? url) => string.IsNullOrEmpty(url) ? http.BaseAddress + "images/provisional.svg" : url.StartsWith('/') ? new Uri(http.BaseAddress!, url).ToString() : url;
    public async Task<T> Get<T>(string ruta) => await Enviar<T>(HttpMethod.Get, ruta, null);
    public async Task<T> Post<T>(string ruta, object dto) => await Enviar<T>(HttpMethod.Post, ruta, dto);
    public async Task Put(string ruta, object dto) => await Enviar<object?>(HttpMethod.Put, ruta, dto);
    public async Task<string> Subir(IBrowserFile archivo)
    {
        using var contenido = new MultipartFormDataContent();
        contenido.Add(new StreamContent(archivo.OpenReadStream(5 * 1024 * 1024)), "archivo", archivo.Name);
        var resultado = await Enviar<JsonElement>(HttpMethod.Post, "api/archivos", null, contenido); return resultado.GetProperty("url").GetString()!;
    }
    private async Task<T> Enviar<T>(HttpMethod metodo, string ruta, object? dto, HttpContent? contenido = null)
    {
        await sesion.GetAuthenticationStateAsync();
        using var request = new HttpRequestMessage(metodo, ruta);
        if (sesion.Actual is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Actual.Token);
        request.Content = contenido ?? (dto is null ? null : JsonContent.Create(dto));
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            string mensaje = "No se pudo completar la solicitud.";
            try { var error = await response.Content.ReadFromJsonAsync<JsonElement>(); mensaje = error.TryGetProperty("title", out var titulo) ? titulo.GetString()! : mensaje; if (error.TryGetProperty("errors", out var errores)) mensaje += " " + string.Join(" ", errores.EnumerateObject().SelectMany(x => x.Value.EnumerateArray().Select(y => y.GetString()))); } catch { }
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized) { await sesion.GuardarAsync(null); mensaje = "Inicie sesión nuevamente. " + mensaje; }
            throw new HttpRequestException(mensaje, null, response.StatusCode);
        }
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default!;
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
