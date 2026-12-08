using ArsPrimera.Autorizaciones.Domain.Catalogos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Configuraciones;

internal sealed class TipoPrestadorConfiguracion : IEntityTypeConfiguration<TipoPrestador>
{
    public void Configure(EntityTypeBuilder<TipoPrestador> builder)
    {
        builder.ToTable("TiposPrestadores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(100).IsUnicode().IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasData(DatosIniciales.TiposPrestadores);
    }
}

internal sealed class TipoServicioConfiguracion : IEntityTypeConfiguration<TipoServicio>
{
    public void Configure(EntityTypeBuilder<TipoServicio> builder)
    {
        builder.ToTable("TiposServicios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(100).IsUnicode().IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasData(DatosIniciales.TiposServicios);
    }
}

internal sealed class IntermediarioConfiguracion : IEntityTypeConfiguration<Intermediario>
{
    public void Configure(EntityTypeBuilder<Intermediario> builder)
    {
        builder.ToTable("Intermediarios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsUnicode().IsRequired();
        builder.Property(x => x.Rnc).HasMaxLength(11);
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasData(DatosIniciales.Intermediarios);
    }
}

internal sealed class ContratanteConfiguracion : IEntityTypeConfiguration<Contratante>
{
    public void Configure(EntityTypeBuilder<Contratante> builder)
    {
        builder.ToTable("Contratantes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsUnicode().IsRequired();
        builder.Property(x => x.Rnc).HasMaxLength(11).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasIndex(x => x.Rnc).IsUnique();

        builder.HasOne<Intermediario>()
            .WithMany()
            .HasForeignKey(x => x.IntermediarioId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(DatosIniciales.Contratantes);
    }
}

internal sealed class AfiliadoConfiguracion : IEntityTypeConfiguration<Afiliado>
{
    public void Configure(EntityTypeBuilder<Afiliado> builder)
    {
        builder.ToTable("Afiliados");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.NumeroAfiliado).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Cedula).HasMaxLength(11).IsFixedLength().IsRequired();
        builder.Property(x => x.Nombres).HasMaxLength(100).IsUnicode().IsRequired();
        builder.Property(x => x.Apellidos).HasMaxLength(100).IsUnicode().IsRequired();
        builder.HasIndex(x => x.NumeroAfiliado).IsUnique();
        builder.HasIndex(x => x.Cedula).IsUnique();
        builder.HasIndex(x => x.ContratanteId);

        builder.HasOne<Contratante>()
            .WithMany()
            .HasForeignKey(x => x.ContratanteId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(DatosIniciales.Afiliados);
    }
}

internal sealed class PrestadorConfiguracion : IEntityTypeConfiguration<Prestador>
{
    public void Configure(EntityTypeBuilder<Prestador> builder)
    {
        builder.ToTable("Prestadores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsUnicode().IsRequired();
        builder.Property(x => x.Rnc).HasMaxLength(11);
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasIndex(x => x.TipoPrestadorId);

        builder.HasOne<TipoPrestador>()
            .WithMany()
            .HasForeignKey(x => x.TipoPrestadorId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(DatosIniciales.Prestadores);
    }
}
