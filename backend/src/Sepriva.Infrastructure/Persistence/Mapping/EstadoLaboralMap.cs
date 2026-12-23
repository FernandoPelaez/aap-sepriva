using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class EstadoLaboralMap : IEntityTypeConfiguration<EstadoLaboral>
{
    public void Configure(EntityTypeBuilder<EstadoLaboral> entity)
    {
        entity.HasNoKey().ToView("v_estado_laboral", "sepriva");
        entity.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        entity.Property(x => x.NumeroEmpleado).HasColumnName("numero_empleado");
        entity.Property(x => x.NombreCompleto).HasColumnName("nombre_completo");
        entity.Property(x => x.FechaIngresoOriginal).HasColumnName("fecha_ingreso_original");
        entity.Property(x => x.PeriodoLaboralId).HasColumnName("periodo_laboral_id");
        entity.Property(x => x.FechaIngresoActual).HasColumnName("fecha_ingreso_actual");
        entity.Property(x => x.FechaReingreso).HasColumnName("fecha_reingreso");
        entity.Property(x => x.FechaBaja).HasColumnName("fecha_baja");
        entity.Property(x => x.MotivoBaja).HasColumnName("motivo_baja");
        entity.Property(x => x.Activo).HasColumnName("activo");
        entity.Property(x => x.AntiguedadDias).HasColumnName("antiguedad_dias");
    }
}
