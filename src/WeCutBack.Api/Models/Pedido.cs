namespace WeCutBack.Api.Models;

public class Pedido
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    public string Estado { get; set; } = "PendienteDePago";
    public decimal Total { get; set; }
}

