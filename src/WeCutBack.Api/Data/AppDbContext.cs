using Microsoft.EntityFrameworkCore;
using WeCutBack.Api.Models;
namespace WeCutBack.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Rol>().ToTable("Roles");
        b.Entity<Usuario>().ToTable("Usuarios");
        b.Entity<Barbero>().ToTable("Barberos");
        b.Entity<HorarioBarbero>().ToTable("HorariosBarbero");
        b.Entity<ExcepcionBarbero>().ToTable("ExcepcionesBarbero");
        b.Entity<Servicio>().ToTable("Servicios");
        b.Entity<BarberoServicio>().ToTable("BarberoServicios");
        b.Entity<Turno>().ToTable("Turnos");
        b.Entity<TurnoServicio>().ToTable("TurnoServicios");
        b.Entity<Producto>().ToTable("Productos");
        b.Entity<Pedido>().ToTable("Pedidos");
        b.Entity<PedidoDetalle>().ToTable("PedidoDetalles");
        b.Entity<ImagenInicio>().ToTable("ImagenesInicio");
        b.Entity<BarberoServicio>().HasKey(x => new { x.BarberoId, x.ServicioId });
        b.Entity<TurnoServicio>().HasKey(x => new { x.TurnoId, x.ServicioId });
        b.Entity<PedidoDetalle>().HasKey(x => new { x.PedidoId, x.ProductoId });
        b.Entity<Usuario>().Property<string>("EmailNormalizado").HasComputedColumnSql("UPPER(LTRIM(RTRIM(Email)))", stored: true);
        b.Entity<Usuario>().HasIndex("EmailNormalizado").IsUnique();
        b.Entity<Rol>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<Rol>().Property(x => x.Nombre).HasMaxLength(30);
        b.Entity<Rol>().HasIndex(x => x.Nombre).IsUnique();
        b.Entity<Usuario>().Property(x => x.Email).HasMaxLength(254);
        b.Entity<Usuario>().Property(x => x.Nombre).HasMaxLength(150);
        b.Entity<Usuario>().Property(x => x.PasswordHash).HasMaxLength(500);
        b.Entity<Barbero>().Property(x => x.FotoUrl).HasMaxLength(1000);
        b.Entity<Barbero>().HasIndex(x => x.UsuarioId).IsUnique();
        b.Entity<HorarioBarbero>().HasIndex(x => new { x.BarberoId, x.DiaSemana }).IsUnique();
        b.Entity<ExcepcionBarbero>().HasIndex(x => new { x.BarberoId, x.Fecha }).IsUnique();
        b.Entity<Servicio>().Property(x => x.Nombre).HasMaxLength(100);
        b.Entity<Servicio>().Property(x => x.Descripcion).HasMaxLength(500);
        b.Entity<Servicio>().HasIndex(x => x.Nombre).IsUnique();
        b.Entity<Turno>().Property(x => x.NombreCliente).HasMaxLength(150);
        b.Entity<Turno>().Property(x => x.NombreBarbero).HasMaxLength(150);
        b.Entity<Turno>().Property(x => x.Estado).HasMaxLength(20);
        b.Entity<Turno>().HasIndex(x => new { x.BarberoId, x.Inicio }).IncludeProperties(x => new { x.Fin, x.Estado, x.UsuarioId });
        b.Entity<Turno>().HasIndex(x => new { x.UsuarioId, x.Inicio });
        b.Entity<TurnoServicio>().Property(x => x.NombreServicio).HasMaxLength(100);
        b.Entity<Producto>().Property(x => x.Nombre).HasMaxLength(150);
        b.Entity<Producto>().Property(x => x.Descripcion).HasMaxLength(1000);
        b.Entity<Producto>().Property(x => x.ImagenUrl).HasMaxLength(1000);
        b.Entity<Pedido>().Property(x => x.Estado).HasMaxLength(25);
        b.Entity<Pedido>().HasIndex(x => new { x.UsuarioId, x.FechaUtc });
        b.Entity<PedidoDetalle>().Property(x => x.NombreProducto).HasMaxLength(150);
        b.Entity<ImagenInicio>().Property(x => x.ImagenUrl).HasMaxLength(1000);
        b.Entity<ImagenInicio>().Property(x => x.TextoAlternativo).HasMaxLength(250);
        b.Entity<Usuario>().HasOne<Rol>().WithMany().HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Barbero>().HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<HorarioBarbero>().HasOne<Barbero>().WithMany().HasForeignKey(x => x.BarberoId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<ExcepcionBarbero>().HasOne<Barbero>().WithMany().HasForeignKey(x => x.BarberoId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<BarberoServicio>().HasOne<Barbero>().WithMany().HasForeignKey(x => x.BarberoId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<BarberoServicio>().HasOne<Servicio>().WithMany().HasForeignKey(x => x.ServicioId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Turno>().HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Turno>().HasOne<Barbero>().WithMany().HasForeignKey(x => x.BarberoId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<TurnoServicio>().HasOne<Turno>().WithMany().HasForeignKey(x => x.TurnoId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<TurnoServicio>().HasOne<Servicio>().WithMany().HasForeignKey(x => x.ServicioId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Pedido>().HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<PedidoDetalle>().HasOne<Pedido>().WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<PedidoDetalle>().HasOne<Producto>().WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.NoAction);
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
            {
                if (property.ClrType == typeof(decimal)) { property.SetPrecision(12); property.SetScale(2); }
                if (property.ClrType == typeof(DateTime)) property.SetColumnType("datetime2(0)");
                if (property.ClrType == typeof(TimeSpan)) property.SetColumnType("time(0)");
            }
    }
}

