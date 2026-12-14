namespace WeCutBack.Api.Models;

public class BarberoServicio
{
    public int BarberoId { get; set; }
    public int ServicioId { get; set; }
    public int? DuracionMinutos { get; set; }
    public bool Activo { get; set; } = true;
}

