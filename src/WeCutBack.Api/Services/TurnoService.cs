using WeCutBack.Api.Models;
using WeCutBack.Api.Repositories;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public class TurnoService(IRepository repo) : ITurnoService
{
    private async Task<List<ServicioTurnoDto>> ServiciosAsync(int barberoId, int[] ids)
    {
        Reglas.Validar(ids.Length > 0 && ids.Length == ids.Distinct().Count(), "Seleccione servicios sin repetir.");
        var generales = await repo.ListarAsync<Servicio>(x => x.Activo && ids.Contains(x.Id));
        var propios = await repo.ListarAsync<BarberoServicio>(x => x.BarberoId == barberoId && x.Activo && ids.Contains(x.ServicioId));
        Reglas.Validar(generales.Count == ids.Length && propios.Count == ids.Length, "El barbero no ofrece todos los servicios seleccionados.");
        return ids.Select(id => { var s = generales.Single(x => x.Id == id); return new ServicioTurnoDto(s.Nombre, propios.Single(x => x.ServicioId == id).DuracionMinutos ?? s.DuracionMinutos, s.Precio); }).ToList();
    }
    public async Task<DisponibilidadDto> DisponibilidadAsync(int barberoId, DateTime fecha, int[] servicios)
    {
        var b = await repo.ObtenerAsync<Barbero>(barberoId);
        Reglas.Validar(b.Activo, "El barbero no está activo.");
        var detalles = await ServiciosAsync(barberoId, servicios);
        int duracion = detalles.Sum(x => x.Duracion);
        var resultado = new DisponibilidadDto([], duracion, detalles.Sum(x => x.Precio));
        var fechaExcepcion = DateOnly.FromDateTime(fecha);
        if ((await repo.ListarAsync<ExcepcionBarbero>(x => x.BarberoId == barberoId && x.Fecha == fechaExcepcion)).Count > 0)
            return resultado with { Aviso = "El barbero no puede trabajar ese día. Elegí otra fecha." };
        var dia = (byte)(fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek);
        var h = (await repo.ListarAsync<HorarioBarbero>(x => x.BarberoId == barberoId && x.DiaSemana == dia && x.Activo)).SingleOrDefault();
        if (h is null || fecha.Date < Reglas.Ahora.Date) return resultado;
        var finDia = fecha.Date.AddDays(1);
        var existentes = await repo.ListarAsync<Turno>(x => x.BarberoId == barberoId && x.Estado != "Cancelado" && x.Inicio < finDia && x.Fin > fecha.Date);
        for (var inicio = fecha.Date + h.HoraInicio; inicio.AddMinutes(duracion) <= fecha.Date + h.HoraFin; inicio = inicio.AddMinutes(b.IntervaloTurnosMinutos))
        {
            var fin = inicio.AddMinutes(duracion);
            // Intervalos adyacentes son válidos; cualquier intersección parcial o total se descarta.
            if (inicio > Reglas.Ahora && !existentes.Any(t => inicio < t.Fin && fin > t.Inicio)) resultado.Horarios.Add(inicio);
        }
        return resultado;
    }
    public async Task<TurnoDto> CrearAsync(int usuarioId, bool admin, CrearTurnoDto dto)
    {
        await using var tx = await repo.TransaccionAsync();
        await repo.BloquearAsync("WeCutBack:CatalogoServicios");
        await repo.BloquearAsync("WeCutBack:Barbero:" + dto.BarberoId);
        var d = await DisponibilidadAsync(dto.BarberoId, dto.Inicio.Date, dto.Servicios);
        if (!d.Horarios.Contains(dto.Inicio)) throw new ConflictoException(d.Aviso ?? "El horario dejó de estar disponible. Seleccione otro.");
        if (dto.UsuarioId.HasValue && !admin && dto.UsuarioId != usuarioId) throw new AccesoException();
        var cliente = await repo.ObtenerAsync<Usuario>(admin ? dto.UsuarioId ?? usuarioId : usuarioId);
        Reglas.Validar(cliente.Activo, "Cliente inactivo.");
        var b = await repo.ObtenerAsync<Barbero>(dto.BarberoId);
        var profesional = await repo.ObtenerAsync<Usuario>(b.UsuarioId);
        var t = new Turno { UsuarioId = cliente.Id, BarberoId = b.Id, Inicio = DateTime.SpecifyKind(dto.Inicio, DateTimeKind.Unspecified), Fin = dto.Inicio.AddMinutes(d.Duracion), NombreCliente = cliente.Nombre, NombreBarbero = profesional.Nombre, Total = d.Total };
        repo.Agregar(t); await repo.GuardarAsync();
        var detalles = await ServiciosAsync(b.Id, dto.Servicios);
        for (int i = 0; i < dto.Servicios.Length; i++) repo.Agregar(new TurnoServicio { TurnoId = t.Id, ServicioId = dto.Servicios[i], NombreServicio = detalles[i].Nombre, Precio = detalles[i].Precio, DuracionMinutos = detalles[i].Duracion });
        await repo.GuardarAsync(); await tx.CommitAsync(); return await MapearAsync(t);
    }
    public async Task<List<TurnoDto>> ListarAsync(int usuarioId, bool admin, int? barberoId, DateTime? fecha)
    {
        if (barberoId.HasValue)
        {
            var b = await repo.ObtenerAsync<Barbero>(barberoId.Value);
            if (!admin && b.UsuarioId != usuarioId) throw new AccesoException();
        }
        var ts = await repo.ListarAsync<Turno>(x => barberoId.HasValue ? x.BarberoId == barberoId.Value : x.UsuarioId == usuarioId);
        if (fecha.HasValue) ts = ts.Where(x => x.Inicio.Date == fecha.Value.Date).ToList();
        var lista = new List<TurnoDto>(); foreach (var t in ts.OrderBy(x => x.Inicio)) lista.Add(await MapearAsync(t)); return lista;
    }
    public async Task EstadoAsync(int id, int usuarioId, bool admin, string estado)
    {
        await using var tx = await repo.TransaccionAsync();
        // Serializar cambios de estado antes de leer evita decidir con un estado anterior.
        await repo.BloquearAsync("WeCutBack:Turno:" + id);
        var t = await repo.ObtenerAsync<Turno>(id);
        await repo.BloquearAsync("WeCutBack:Barbero:" + t.BarberoId);
        if (!admin && t.UsuarioId != usuarioId) throw new AccesoException();
        Reglas.Validar(estado is "Cancelado" or "Completado", "Estado inválido.");
        if (!admin && (estado != "Cancelado" || t.Inicio <= Reglas.Ahora)) throw new AccesoException();
        if (t.Estado != "Confirmado") throw new ConflictoException("El turno ya fue resuelto.");
        if (estado == "Completado" && t.Fin > Reglas.Ahora) throw new ConflictoException("El turno todavía no finalizó.");
        t.Estado = estado; await repo.GuardarAsync(); await tx.CommitAsync();
    }
    private async Task<TurnoDto> MapearAsync(Turno t) => new(t.Id, t.UsuarioId, t.BarberoId, t.Inicio, t.Fin, t.NombreCliente, t.NombreBarbero, t.Estado, t.Total, (await repo.ListarAsync<TurnoServicio>(x => x.TurnoId == t.Id)).Select(x => new ServicioTurnoDto(x.NombreServicio, x.DuracionMinutos, x.Precio)).ToList());
}
public class AccesoException : Exception;

