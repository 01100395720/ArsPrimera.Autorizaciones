using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Domain.Catalogos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Configuraciones;

internal sealed class AutorizacionConfiguracion : IEntityTypeConfiguration<Autorizacion>
{
    public const string IdempotencyKey = "IdempotencyKey";
    public const string HashSolicitud = "HashSolicitud";

    public void Configure(EntityTypeBuilder<Autorizacion> builder)
    {
        builder.ToTable("Autorizaciones", tabla =>
        {
            tabla.HasCheckConstraint("CK_Autorizaciones_Estado", "[Estado] IN (1, 2)");
            tabla.HasCheckConstraint("CK_Autorizaciones_Montos",
                "[MontoReclamadoTotal] > 0 AND [MontoArsTotal] >= 0 AND [MontoAfiliadoTotal] >= 0 " +
                "AND [MontoArsTotal] + [MontoAfiliadoTotal] = [MontoReclamadoTotal]");
            tabla.HasCheckConstraint("CK_Autorizaciones_Inactivacion",
                "([Estado] = 1 AND [FechaInactivacion] IS NULL) OR ([Estado] = 2 AND [FechaInactivacion] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.NumeroAutorizacion).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Observaciones).HasMaxLength(500).IsUnicode();
        builder.Property(x => x.Estado).HasConversion<byte>();
        builder.Property(x => x.FechaCreacion).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.CreadoPor).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ModificadoPor).HasMaxLength(100);
        builder.Property(x => x.InactivadoPor).HasMaxLength(100);
        builder.Property(x => x.MotivoInactivacion).HasMaxLength(250).IsUnicode();
        builder.Property(x => x.RowVersion).IsRowVersion();

        // La idempotencia es un detalle de persistencia, no del dominio.
        builder.Property<string?>(IdempotencyKey).HasMaxLength(100);
        builder.Property<string?>(HashSolicitud).HasMaxLength(64).IsFixedLength();

        builder.HasIndex(x => x.NumeroAutorizacion).IsUnique();

        builder.HasIndex(IdempotencyKey)
            .IsUnique()
            .HasFilter($"[{IdempotencyKey}] IS NOT NULL");

        builder.HasIndex(x => new { x.FechaServicio, x.Id })
            .IsDescending()
            .IncludeProperties(x => new
            {
                x.NumeroAutorizacion,
                x.Estado,
                x.AfiliadoId,
                x.PrestadorId,
                x.MontoReclamadoTotal,
                x.MontoArsTotal,
                x.MontoAfiliadoTotal
            })
            .HasDatabaseName("IX_Autorizaciones_FechaServicio");

        builder.HasIndex(x => new { x.AfiliadoId, x.FechaServicio });
        builder.HasIndex(x => new { x.PrestadorId, x.FechaServicio });
        builder.HasIndex(x => new { x.Estado, x.FechaServicio });

        builder.HasOne<Afiliado>()
            .WithMany()
            .HasForeignKey(x => x.AfiliadoId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Prestador>()
            .WithMany()
            .HasForeignKey(x => x.PrestadorId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.Detalles)
            .WithOne()
            .HasForeignKey(x => x.AutorizacionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(x => x.Detalles).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
