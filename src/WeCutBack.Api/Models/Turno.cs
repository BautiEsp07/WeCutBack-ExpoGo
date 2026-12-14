namespace WeCutBack.Api.Models;

public class Turno
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int BarberoId { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }
    public string Estado { get; set; } = "Confirmado";
    public string NombreCliente { get; set; } = "";
    public string NombreBarbero { get; set; } = "";
    public decimal Total { get; set; }
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;
}

