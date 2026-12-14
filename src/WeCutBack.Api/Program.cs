using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WeCutBack.Api.Data;
using WeCutBack.Api.Models;
using WeCutBack.Api.Repositories;
using WeCutBack.Api.Services;
var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment() && string.IsNullOrEmpty(builder.Configuration["Jwt:Key"]))
    builder.Configuration["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
var key = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(key) || key.Length < 32) throw new InvalidOperationException("Configure Jwt:Key mediante secretos o variable de entorno.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IRepository, Repository>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<ITurnoService, TurnoService>();
builder.Services.AddScoped<IBarberoService, BarberoService>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();
builder.Services.AddControllers();
// Solo el perfil Expo de desarrollo admite los orígenes de esta PC en la LAN.
var origenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "http://localhost:5200" };
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("WeCutBack:Mobile"))
{
    origenes.Add("http://127.0.0.1:5200");
    foreach (var interfaz in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
    {
        if (interfaz.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
        foreach (var direccion in interfaz.GetIPProperties().UnicastAddresses)
            if (direccion.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                origenes.Add($"http://{direccion.Address}:5200");
    }
}
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origenes.ToArray()).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new() { ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true, ValidIssuer = "WeCutBack", ValidAudience = "WeCutBack", IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), ClockSkew = TimeSpan.FromSeconds(15) };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var repo = context.HttpContext.RequestServices.GetRequiredService<IRepository>();
            var id = int.Parse(context.Principal!.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var u = (await repo.ListarAsync<Usuario>(x => x.Id == id && x.Activo)).SingleOrDefault();
            if (u is null) context.Fail("Cuenta inactiva.");
        }
    };
});
builder.Services.AddAuthorization();
var app = builder.Build();
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception ex)
    {
        int status = ex switch { AccesoException => 403, UnauthorizedAccessException => 401, KeyNotFoundException => 404, ConflictoException => 409, ArgumentException => 400, DbUpdateException => 409, _ => 500 };
        if (status == 500) app.Logger.LogError(ex, "Error inesperado");
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { title = status == 500 ? "No se pudo completar la operación." : ex is DbUpdateException ? "Los datos entran en conflicto con un registro existente." : ex.Message, status });
    }
});
app.UseCors(); app.UseStaticFiles(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
app.MapGet("/health", async (AppDbContext db) => await db.Database.CanConnectAsync() ? Results.Ok(new { estado = "SQL Server conectado" }) : Results.Problem("SQL Server no disponible"));
app.Run();
