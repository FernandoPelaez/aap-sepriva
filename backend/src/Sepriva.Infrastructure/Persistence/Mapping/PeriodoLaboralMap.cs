using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class PeriodoLaboralMap : IEntityTypeConfiguration<PeriodoLaboral>
{
    public void Configure(EntityTypeBuilder<PeriodoLaboral> entity)
    {
        entity.ToTable("periodos_laborales", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        entity.Property(x => x.FechaIngreso).HasColumnName("fecha_ingreso");
        entity.Property(x => x.TipoIngreso).HasColumnName("tipo_ingreso")
            .HasConversion(x => x.ToString().ToLowerInvariant(), x => Enum.Parse<TipoIngreso>(x, true));
        entity.Property(x => x.FechaBaja).HasColumnName("fecha_baja");
        entity.Property(x => x.MotivoBaja).HasColumnName("motivo_baja");
    }
}
