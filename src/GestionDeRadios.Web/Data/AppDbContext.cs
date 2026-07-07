using GestionDeRadios.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Estatus> Estatus => Set<Estatus>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Colaborador> Colaboradores => Set<Colaborador>();
    public DbSet<Radio> Radios => Set<Radio>();
    public DbSet<OrdenServicio> Ordenes => Set<OrdenServicio>();
    public DbSet<RegistroAccesorio> Accesorios => Set<RegistroAccesorio>();
    public DbSet<HistorialEstatus> Historial => Set<HistorialEstatus>();
    public DbSet<Parametro> Parametros => Set<Parametro>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Estatus>(e =>
        {
            e.ToTable("Estatus", "cat");
            e.HasKey(x => x.EstatusId);
        });

        b.Entity<Rol>(e =>
        {
            e.ToTable("Rol", "seg");
            e.HasKey(x => x.RolId);
        });

        b.Entity<Usuario>(e =>
        {
            e.ToTable("Usuario", "seg");
            e.HasKey(x => x.UsuarioId);
            e.Property(x => x.UsuarioLogin).HasColumnName("Usuario");
            e.HasOne(x => x.Rol).WithMany(r => r.Usuarios).HasForeignKey(x => x.RolId);
        });

        b.Entity<Colaborador>(e =>
        {
            e.ToTable("Colaborador", "dbo");
            e.HasKey(x => x.ClaveNomina);
            IgnoreOnSave(e.Property(x => x.NombreCompleto).Metadata);
        });

        b.Entity<Radio>(e =>
        {
            e.ToTable("Radio", "dbo");
            e.HasKey(x => x.RadioId);
        });

        b.Entity<OrdenServicio>(e =>
        {
            e.ToTable("OrdenServicio", "dbo");
            e.HasKey(x => x.OrdenServicioId);
            IgnoreOnSave(e.Property(x => x.Anio).Metadata);
            e.HasOne(x => x.Radio).WithMany().HasForeignKey(x => x.RadioId);
            e.HasOne(x => x.Estatus).WithMany().HasForeignKey(x => x.EstatusId);
            e.HasOne(x => x.Colaborador).WithMany().HasForeignKey(x => x.ClaveNomina);
        });

        b.Entity<RegistroAccesorio>(e =>
        {
            e.ToTable("RegistroAccesorio", "dbo");
            e.HasKey(x => x.RegistroAccesorioId);
            IgnoreOnSave(e.Property(x => x.Anio).Metadata);
            e.HasOne(x => x.Estatus).WithMany().HasForeignKey(x => x.EstatusId);
            e.HasOne(x => x.Colaborador).WithMany().HasForeignKey(x => x.ClaveNomina);
        });

        b.Entity<HistorialEstatus>(e =>
        {
            e.ToTable("HistorialEstatus", "dbo");
            e.HasKey(x => x.HistorialEstatusId);
            e.HasOne(x => x.OrdenServicio).WithMany(o => o.Historial).HasForeignKey(x => x.OrdenServicioId);
            e.HasOne(x => x.RegistroAccesorio).WithMany().HasForeignKey(x => x.RegistroAccesorioId);
            e.HasOne(x => x.EstatusAnterior).WithMany().HasForeignKey(x => x.EstatusAnteriorId);
            e.HasOne(x => x.EstatusNuevo).WithMany().HasForeignKey(x => x.EstatusNuevoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        b.Entity<Parametro>(e =>
        {
            e.ToTable("Parametro", "dbo");
            e.HasKey(x => x.Clave);
        });
    }

    // Marca una columna como generada por la base (calculada): EF nunca la escribe pero la lee.
    private static void IgnoreOnSave(Microsoft.EntityFrameworkCore.Metadata.IMutableProperty p)
    {
        p.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate;
        p.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
        p.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
    }
}
