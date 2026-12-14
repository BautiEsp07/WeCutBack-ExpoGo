using Microsoft.AspNetCore.Identity;
using WeCutBack.Api.Models;
using WeCutBack.Api.Repositories;
using WeCutBack.Contracts;
namespace WeCutBack.Api.Services;

public class BarberoService(IRepository repo) : IBarberoService
{
    private async Task<Barbero> AutorizarAsync(int id, int actor, bool admin) { var b = await repo.ObtenerAsync<Barbero>(id); if (!admin && b.UsuarioId != actor) throw new AccesoException(); return b; }
    public async Task<List<BarberoDto>> ListarAsync(bool todos)
    {
        var lista = new List<BarberoDto>();
        foreach (var b in await repo.ListarAsync<Barbero>(x => todos || x.Activo))
        {
            var u = await repo.ObtenerAsync<Usuario>(b.UsuarioId);
            lista.Add(new() { Id = b.Id, UsuarioId = u.Id, Nombre = u.Nombre, Email = todos ? u.Email : "", FotoUrl = b.FotoUrl, Activo = b.Activo, IntervaloTurnosMinutos = b.IntervaloTurnosMinutos, Servicios = (await repo.ListarAsync<BarberoServicio>(x => x.BarberoId == b.Id)).Select(x => new DuracionDto { ServicioId = x.ServicioId, DuracionMinutos = x.DuracionMinutos, Activo = x.Activo }).ToList() });
        }
        return lista;
    }
    public async Task<List<HorarioDto>> HorariosAsync(int id, int actor, bool admin)
    {
        await AutorizarAsync(id, actor, admin);
        return (await repo.ListarAsync<HorarioBarbero>(x => x.BarberoId == id)).OrderBy(x => x.DiaSemana).Select(x => new HorarioDto { DiaSemana = x.DiaSemana, HoraInicio = x.HoraInicio, HoraFin = x.HoraFin, Activo = x.Activo }).ToList();
    }
    public async Task GuardarHorariosAsync(int id, int actor, bool admin, List<HorarioDto> horarios)
    {
        Reglas.Validar(horarios.Count == 6 && horarios.Select(x => x.DiaSemana).Order().SequenceEqual(new byte[] { 1, 2, 3, 4, 5, 6 }), "Indique los seis días, de lunes a sábado.");
        foreach (var h in horarios) Reglas.Validar((h.DiaSemana == 6 || h.Activo) && h.HoraInicio >= TimeSpan.Zero && h.HoraFin < TimeSpan.FromDays(1) && h.HoraInicio < h.HoraFin && h.HoraInicio.Seconds == 0 && h.HoraFin.Seconds == 0, "Horario inválido. Lunes a viernes son obligatorios.");
        await using var tx = await repo.TransaccionAsync(); await repo.BloquearAsync("WeCutBack:Barbero:" + id); await AutorizarAsync(id, actor, admin);
        foreach (var t in await repo.ListarAsync<Turno>(x => x.BarberoId == id && x.Estado == "Confirmado" && x.Fin > Reglas.Ahora))
        {
            var h = horarios.SingleOrDefault(x => x.DiaSemana == (byte)t.Inicio.DayOfWeek);
            if (h is null || !h.Activo || t.Inicio.TimeOfDay < h.HoraInicio || t.Fin.TimeOfDay > h.HoraFin) throw new ConflictoException("El cambio deja turnos confirmados fuera del horario. Resuelva esos turnos primero.");
        }
        foreach (var h in await repo.ListarAsync<HorarioBarbero>(x => x.BarberoId == id)) { var d = horarios.Single(x => x.DiaSemana == h.DiaSemana); h.HoraInicio = d.HoraInicio; h.HoraFin = d.HoraFin; h.Activo = d.Activo; }
        await repo.GuardarAsync(); await tx.CommitAsync();
    }
    public async Task<List<DateOnly>> ExcepcionesAsync(int id, int actor, bool admin)
    {
        await AutorizarAsync(id, actor, admin);
        var hoy = DateOnly.FromDateTime(Reglas.Ahora);
        return (await repo.ListarAsync<ExcepcionBarbero>(x => x.BarberoId == id && x.Fecha >= hoy))
            .Select(x => x.Fecha).Order().ToList();
    }
    public async Task GuardarExcepcionesAsync(int id, int actor, bool admin, List<DateOnly> fechas)
    {
        var ahora = Reglas.Ahora;
        var hoy = DateOnly.FromDateTime(ahora);
        Reglas.Validar(fechas.Count == fechas.Distinct().Count(), "No repita fechas de excepción.");
        Reglas.Validar(fechas.All(x => x >= hoy), "Las excepciones deben ser para hoy o una fecha futura.");
        await using var tx = await repo.TransaccionAsync();
        await repo.BloquearAsync("WeCutBack:Barbero:" + id);
        await AutorizarAsync(id, actor, admin);
        var existentes = await repo.ListarAsync<ExcepcionBarbero>(x => x.BarberoId == id && x.Fecha >= hoy);
        var nuevas = fechas.Except(existentes.Select(x => x.Fecha)).ToHashSet();
        var turnos = await repo.ListarAsync<Turno>(x => x.BarberoId == id && x.Estado == "Confirmado" && x.Fin > ahora);
        var conflicto = turnos.FirstOrDefault(x => nuevas.Contains(DateOnly.FromDateTime(x.Inicio)));
        if (conflicto is not null)
            throw new ConflictoException($"El {conflicto.Inicio:dd/MM/yyyy} tiene turnos confirmados. Resolvelos antes de marcar una excepción.");
        foreach (var existente in existentes.Where(x => !fechas.Contains(x.Fecha))) repo.Eliminar(existente);
        foreach (var fecha in nuevas) repo.Agregar(new ExcepcionBarbero { BarberoId = id, Fecha = fecha });
        await repo.GuardarAsync();
        await tx.CommitAsync();
    }
    public async Task ConfigurarAsync(int id, int actor, bool admin, ConfiguracionDto dto)
    {
        Reglas.Duracion(dto.IntervaloTurnosMinutos, 240);
        Reglas.Validar(dto.Servicios.Select(x => x.ServicioId).Distinct().Count() == dto.Servicios.Count, "Servicios repetidos.");
        foreach (var d in dto.Servicios) if (d.DuracionMinutos.HasValue) Reglas.Duracion(d.DuracionMinutos.Value);
        await using var tx = await repo.TransaccionAsync(); await repo.BloquearAsync("WeCutBack:Barbero:" + id);
        var b = await AutorizarAsync(id, actor, admin); b.IntervaloTurnosMinutos = dto.IntervaloTurnosMinutos;
        var existentes = await repo.ListarAsync<BarberoServicio>(x => x.BarberoId == id);
        foreach (var d in dto.Servicios)
        {
            await repo.ObtenerAsync<Servicio>(d.ServicioId);
            var e = existentes.SingleOrDefault(x => x.ServicioId == d.ServicioId);
            if (e is null) { e = new() { BarberoId = id, ServicioId = d.ServicioId }; repo.Agregar(e); }
            e.Activo = d.Activo; e.DuracionMinutos = d.DuracionMinutos;
        }
        await repo.GuardarAsync(); await tx.CommitAsync();
    }
    public async Task<int> GuardarAsync(int id, GuardarBarberoDto dto)
    {
        Reglas.Url(dto.FotoUrl);
        await using var tx = await repo.TransaccionAsync(); await repo.BloquearAsync("WeCutBack:Barbero:" + id);
        Barbero b; Usuario u;
        if (id == 0)
        {
            var email = dto.Email.Trim().ToUpperInvariant();
            if ((await repo.ListarAsync<Usuario>(x => x.Email.ToUpper() == email)).Count > 0) throw new ConflictoException("Correo ya registrado.");
            u = new() { Nombre = dto.Nombre.Trim(), Email = dto.Email.Trim(), RolId = 2, Activo = dto.Activo };
            u.PasswordHash = new PasswordHasher<Usuario>().HashPassword(u, dto.Password); repo.Agregar(u); await repo.GuardarAsync();
            b = new() { UsuarioId = u.Id }; repo.Agregar(b); await repo.GuardarAsync();
            for (byte dia = 1; dia <= 6; dia++) repo.Agregar(new HorarioBarbero { BarberoId = b.Id, DiaSemana = dia, HoraInicio = TimeSpan.FromHours(10), HoraFin = TimeSpan.FromHours(20), Activo = dia < 6 });
            foreach (var s in await repo.ListarAsync<Servicio>(x => x.Activo)) repo.Agregar(new BarberoServicio { BarberoId = b.Id, ServicioId = s.Id });
        }
        else
        {
            b = await repo.ObtenerAsync<Barbero>(id); u = await repo.ObtenerAsync<Usuario>(b.UsuarioId);
            if (!dto.Activo && (await repo.ListarAsync<Turno>(x => x.BarberoId == id && x.Estado == "Confirmado" && x.Fin > Reglas.Ahora)).Count > 0) throw new ConflictoException("Cancele los turnos futuros antes de desactivar.");
            var email = dto.Email.Trim().ToUpperInvariant();
            if ((await repo.ListarAsync<Usuario>(x => x.Id != u.Id && x.Email.ToUpper() == email)).Count > 0) throw new ConflictoException("Correo ya registrado.");
            u.Email = dto.Email.Trim();
        }
        u.Nombre = dto.Nombre.Trim(); u.Activo = dto.Activo; b.Activo = dto.Activo; b.FotoUrl = dto.FotoUrl;
        await repo.GuardarAsync(); await tx.CommitAsync(); return b.Id;
    }
}
