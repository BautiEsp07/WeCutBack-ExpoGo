using System.ComponentModel.DataAnnotations;
namespace WeCutBack.Contracts;

public class LoginDto
{
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, MinLength(8), MaxLength(128)] public string Password { get; set; } = "";
}
public class RegistroDto : LoginDto { [Required, MaxLength(150)] public string Nombre { get; set; } = ""; }
public record UsuarioDto(int Id, string Nombre, string Email, string Rol);
public record SesionDto(string Token, UsuarioDto Usuario);
public class PerfilDto { [Required, MaxLength(150)] public string Nombre { get; set; } = ""; }
public class CrearTurnoDto { public int BarberoId { get; set; } public DateTime Inicio { get; set; } public int[] Servicios { get; set; } = []; public int? UsuarioId { get; set; } }
public record ServicioTurnoDto(string Nombre, int Duracion, decimal Precio);
public record TurnoDto(int Id, int UsuarioId, int BarberoId, DateTime Inicio, DateTime Fin, string NombreCliente, string NombreBarbero, string Estado, decimal Total, List<ServicioTurnoDto> Servicios);
public record DisponibilidadDto(List<DateTime> Horarios, int Duracion, decimal Total, string? Aviso = null);
public class ServicioDto
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Nombre { get; set; } = "";
    [MaxLength(500)] public string? Descripcion { get; set; }
    [Range(0, 9999999999d)] public decimal Precio { get; set; }
    [Range(5, 480)] public int DuracionMinutos { get; set; } = 30;
    public bool Activo { get; set; } = true;
}
public class ProductoDto
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Nombre { get; set; } = "";
    [Required, MaxLength(1000)] public string Descripcion { get; set; } = "";
    [Range(0, 9999999999d)] public decimal Precio { get; set; }
    [Range(0, int.MaxValue)] public int Stock { get; set; }
    [MaxLength(1000)] public string? ImagenUrl { get; set; }
    public bool Activo { get; set; } = true;
}
public class ImagenDto
{
    public int Id { get; set; }
    [Required, MaxLength(1000)] public string ImagenUrl { get; set; } = "";
    [Required, MaxLength(250)] public string TextoAlternativo { get; set; } = "";
    [Range(0, int.MaxValue)] public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}
public class HorarioDto
{
    public byte DiaSemana { get; set; }
    public TimeSpan HoraInicio { get; set; } = TimeSpan.FromHours(10);
    public TimeSpan HoraFin { get; set; } = TimeSpan.FromHours(20); public bool Activo { get; set; } = true;
}
public class DuracionDto { public int ServicioId { get; set; } public int? DuracionMinutos { get; set; } public bool Activo { get; set; } = true; }
public class ConfiguracionDto { public int IntervaloTurnosMinutos { get; set; } = 30; public List<DuracionDto> Servicios { get; set; } = []; }
public class BarberoDto
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = ""; public string? FotoUrl { get; set; }
    public bool Activo { get; set; } = true;
    public int IntervaloTurnosMinutos { get; set; } = 30; public List<DuracionDto> Servicios { get; set; } = [];
}
public class GuardarBarberoDto : RegistroDto { public string? FotoUrl { get; set; } public bool Activo { get; set; } = true; }
public class LineaPedidoDto { public int ProductoId { get; set; } [Range(1, 10000)] public int Cantidad { get; set; } = 1; }
public class CrearPedidoDto { public List<LineaPedidoDto> Lineas { get; set; } = []; }
public record DetallePedidoDto(int ProductoId, string Nombre, int Cantidad, decimal Precio);
public record PedidoDto(int Id, int UsuarioId, DateTime FechaUtc, string Estado, decimal Total, List<DetallePedidoDto> Detalles);
public class EstadoDto { [Required] public string Estado { get; set; } = ""; }

