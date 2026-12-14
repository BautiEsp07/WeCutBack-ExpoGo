namespace WeCutBack.Api.Models;

public class Servicio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public int DuracionMinutos { get; set; } = 30;
    public bool Activo { get; set; } = true;
}

