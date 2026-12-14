using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.Authorization;
using WeCutBack.Web;
using WeCutBack.Web.Authentication;
using WeCutBack.Web.Services;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new System.Globalization.CultureInfo("es-UY");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new System.Globalization.CultureInfo("es-UY");
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
// En el celular, localhost apunta al teléfono, no a la PC que ejecuta la API.
// Conserva las URLs personalizadas y sustituye únicamente la URL local original.
var apiUrl = new Uri(builder.Configuration["ApiUrl"] ?? "http://localhost:5100");
var webUrl = new Uri(builder.HostEnvironment.BaseAddress);
if (apiUrl.IsLoopback && !webUrl.IsLoopback)
    apiUrl = new UriBuilder(apiUrl) { Host = webUrl.Host }.Uri;
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = apiUrl });
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<Sesion>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<Sesion>());
builder.Services.AddScoped<ApiService>();
builder.Services.AddScoped<CarritoService>();
await builder.Build().RunAsync();
