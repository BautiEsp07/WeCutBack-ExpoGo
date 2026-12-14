using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace WeCutBack.Api.Controllers;

[Authorize(Roles = "Administrador"), Route("api/archivos")]
public class ArchivoController(IWebHostEnvironment env) : ApiController
{
    [HttpPost, RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<object> Subir(IFormFile archivo)
    {
        if (archivo.Length == 0 || archivo.Length > 5 * 1024 * 1024) throw new ArgumentException("Máximo 5 MB.");
        using var buffer = new MemoryStream(); await archivo.CopyToAsync(buffer); var bytes = buffer.ToArray();
        string extension;
        if (bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) extension = ".png";
        else if (bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255) extension = ".jpg";
        else if (bytes.Length >= 12 && System.Text.Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP") extension = ".webp";
        else throw new ArgumentException("Formato inválido. Use PNG, JPEG o WebP.");
        var nombre = Guid.NewGuid().ToString("N") + extension;
        var carpeta = Path.Combine(env.ContentRootPath, "wwwroot", "uploads"); Directory.CreateDirectory(carpeta);
        await System.IO.File.WriteAllBytesAsync(Path.Combine(carpeta, nombre), bytes);
        return new { url = "/uploads/" + nombre };
    }
}
