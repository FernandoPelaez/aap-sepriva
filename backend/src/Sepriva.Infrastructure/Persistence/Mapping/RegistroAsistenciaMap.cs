using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class RegistroAsistenciaMap : IEntityTypeConfiguration<RegistroAsistencia>
{
    public void Configure(EntityTypeBuilder<RegistroAsistencia> entity)
    {
        entity.ToTable("registros_asistencia", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.Fecha).HasColumnName("fecha");
        entity.Property(x => x.SupervisorId).HasColumnName("supervisor_id");
        entity.Property(x => x.Jornada).HasColumnName("jornada")
            .HasConversion(x => x.ToString().ToLowerInvariant(), x => Enum.Parse<JornadaAsistencia>(x, true));
        entity.Property(x => x.UsuarioId).HasColumnName("usuario_id");
        entity.Property(x => x.CreadoEn).HasColumnName("creado_en").ValueGeneratedOnAdd();
    }
}
