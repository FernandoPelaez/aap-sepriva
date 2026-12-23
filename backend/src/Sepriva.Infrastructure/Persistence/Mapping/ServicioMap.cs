using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class ServicioMap : IEntityTypeConfiguration<Servicio>
{
    public void Configure(EntityTypeBuilder<Servicio> entity)
    {
        entity.ToTable("servicios", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.Clave).HasColumnName("clave");
        entity.Property(x => x.Nombre).HasColumnName("nombre");
        entity.Property(x => x.Tipo).HasColumnName("tipo")
            .HasConversion(x => x.ToString().ToLowerInvariant(), x => Enum.Parse<TipoServicio>(x, true));
        entity.Property(x => x.Activo).HasColumnName("activo");
    }
}
