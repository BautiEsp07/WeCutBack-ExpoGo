namespace WeCutBack.Api.Models;

public class Barbero
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int IntervaloTurnosMinutos { get; set; } = 30;
    public string? FotoUrl { get; set; }
    public bool Activo { get; set; } = true;
}

