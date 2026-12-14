namespace WeCutBack.Api.Models;

public class TurnoServicio
{
    public int TurnoId { get; set; }
    public int ServicioId { get; set; }
    public string NombreServicio { get; set; } = "";
    public int DuracionMinutos { get; set; }
    public decimal Precio { get; set; }
}

