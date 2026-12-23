using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class AsistenciaDetalleMap : IEntityTypeConfiguration<AsistenciaDetalle>
{
    public void Configure(EntityTypeBuilder<AsistenciaDetalle> entity)
    {
        entity.HasNoKey().ToView("v_asistencias", "sepriva");
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.RegistroAsistenciaId).HasColumnName("registro_asistencia_id");
        entity.Property(x => x.Fecha).HasColumnName("fecha");
        entity.Property(x => x.Jornada).HasColumnName("jornada")
            .HasConversion(x => x.ToString().ToLowerInvariant(), x => Enum.Parse<JornadaAsistencia>(x, true));
        entity.Property(x => x.SupervisorId).HasColumnName("supervisor_id");
        entity.Property(x => x.Supervisor).HasColumnName("supervisor");
        entity.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        entity.Property(x => x.NumeroEmpleado).HasColumnName("numero_empleado");
        entity.Property(x => x.Empleado).HasColumnName("empleado");
        entity.Property(x => x.PeriodoLaboralId).HasColumnName("periodo_laboral_id");
        entity.Property(x => x.ServicioId).HasColumnName("servicio_id");
        entity.Property(x => x.Estado).HasColumnName("estado")
            .HasConversion(x => x.ToString().ToLowerInvariant(), x => Enum.Parse<EstadoAsistencia>(x, true));
        entity.Property(x => x.ClaveServicio).HasColumnName("clave_servicio");
        entity.Property(x => x.Servicio).HasColumnName("servicio");
        entity.Property(x => x.RegistradoEn).HasColumnName("registrado_en");
    }
}
