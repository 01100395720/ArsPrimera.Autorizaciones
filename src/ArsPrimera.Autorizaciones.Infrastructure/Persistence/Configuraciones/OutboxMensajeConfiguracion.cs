using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Configuraciones;

internal sealed class OutboxMensajeConfiguracion : IEntityTypeConfiguration<OutboxMensaje>
{
    public void Configure(EntityTypeBuilder<OutboxMensaje> builder)
    {
        builder.ToTable("OutboxMensajes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TipoEvento).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Payload).IsUnicode().IsRequired();
        builder.Property(x => x.FechaCreacion).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.UltimoError).HasMaxLength(1000).IsUnicode();

        builder.HasIndex(x => x.Id)
            .HasFilter("[FechaProcesado] IS NULL")
            .HasDatabaseName("IX_OutboxMensajes_Pendientes");
    }
}
