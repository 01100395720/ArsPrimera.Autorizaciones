using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Domain.Catalogos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Configuraciones;

internal sealed class AutorizacionDetalleConfiguracion : IEntityTypeConfiguration<AutorizacionDetalle>
{
    public void Configure(EntityTypeBuilder<AutorizacionDetalle> builder)
    {
        builder.ToTable("AutorizacionesDetalle", tabla =>
        {
            tabla.HasCheckConstraint("CK_AutorizacionesDetalle_MontoReclamado", "[MontoReclamado] > 0");
            tabla.HasCheckConstraint("CK_AutorizacionesDetalle_Porcentaje", "[PorcentajeCobertura] BETWEEN 0 AND 100");
            tabla.HasCheckConstraint("CK_AutorizacionesDetalle_Distribucion",
                "[MontoArs] >= 0 AND [MontoAfiliado] >= 0 AND [MontoArs] + [MontoAfiliado] = [MontoReclamado]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Descripcion).HasMaxLength(250).IsUnicode();
        builder.Property(x => x.PorcentajeCobertura).HasPrecision(5, 2);

        builder.HasIndex(x => x.AutorizacionId);

        builder.HasOne<TipoServicio>()
            .WithMany()
            .HasForeignKey(x => x.TipoServicioId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
