namespace WeCutBack.Api.Models;

public class HorarioBarbero
{
    public int Id { get; set; }
    public int BarberoId { get; set; }
    public byte DiaSemana { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public bool Activo { get; set; } = true;
}

