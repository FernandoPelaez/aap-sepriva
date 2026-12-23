using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class AsistenciaMap : IEntityTypeConfiguration<Asistencia>
{
    public void Configure(EntityTypeBuilder<Asistencia> entity)
    {
        entity.ToTable("asistencias", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.RegistroAsistenciaId).HasColumnName("registro_asistencia_id");
        entity.Property(x => x.PeriodoLaboralId).HasColumnName("periodo_laboral_id");
        entity.Property(x => x.ServicioId).HasColumnName("servicio_id");
        entity.Property(x => x.Estado).HasColumnName("estado")
            .HasConversion(x => x.ToString().ToLowerInvariant(), x => Enum.Parse<EstadoAsistencia>(x, true));
        entity.Property(x => x.RegistradoEn).HasColumnName("registrado_en").ValueGeneratedOnAdd();
    }
}
