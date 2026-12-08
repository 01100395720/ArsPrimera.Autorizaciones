using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Domain.Catalogos;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence;

public sealed class AutorizacionesDbContext(DbContextOptions<AutorizacionesDbContext> options) : DbContext(options)
{
    public const string SecuenciaAutorizacion = "SecuenciaAutorizacion";

    public DbSet<Autorizacion> Autorizaciones => Set<Autorizacion>();

    public DbSet<AutorizacionDetalle> AutorizacionesDetalle => Set<AutorizacionDetalle>();

    public DbSet<Afiliado> Afiliados => Set<Afiliado>();

    public DbSet<Intermediario> Intermediarios => Set<Intermediario>();

    public DbSet<Prestador> Prestadores => Set<Prestador>();

    public DbSet<Contratante> Contratantes => Set<Contratante>();

    public DbSet<TipoPrestador> TiposPrestadores => Set<TipoPrestador>();

    public DbSet<TipoServicio> TiposServicios => Set<TipoServicio>();

    public DbSet<OutboxMensaje> OutboxMensajes => Set<OutboxMensaje>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>(SecuenciaAutorizacion).StartsAt(1).IncrementsBy(1);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AutorizacionesDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().AreUnicode(false);
    }
}
