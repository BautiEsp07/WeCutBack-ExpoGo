using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using WeCutBack.Contracts;
namespace WeCutBack.Web.Authentication;

public class Sesion(IJSRuntime js) : AuthenticationStateProvider
{
    public SesionDto? Actual { get; private set; }
    private bool cargada;
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!cargada) { cargada = true; try { var valor = await js.InvokeAsync<string?>("sessionStorage.getItem", "wecutback.sesion"); if (valor is not null) Actual = JsonSerializer.Deserialize<SesionDto>(valor); } catch { Actual = null; } }
        if (Actual is not null)
        {
            try
            {
                var texto = Actual.Token.Split('.')[1].Replace('-', '+').Replace('_', '/'); texto = texto.PadRight((texto.Length + 3) / 4 * 4, '=');
                var payload = JsonDocument.Parse(Convert.FromBase64String(texto));
                if (payload.RootElement.GetProperty("exp").GetInt64() <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) Actual = null;
            }
            catch { Actual = null; }
        }
        var u = Actual?.Usuario;
        return new(new ClaimsPrincipal(u is null ? new ClaimsIdentity() : new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Nombre), new Claim(ClaimTypes.Role, u.Rol)], "jwt")));
    }
    public async Task GuardarAsync(SesionDto? sesion) { Actual = sesion; cargada = true; if (sesion is null) await js.InvokeVoidAsync("sessionStorage.removeItem", "wecutback.sesion"); else await js.InvokeVoidAsync("sessionStorage.setItem", "wecutback.sesion", JsonSerializer.Serialize(sesion)); NotifyAuthenticationStateChanged(GetAuthenticationStateAsync()); }
}
