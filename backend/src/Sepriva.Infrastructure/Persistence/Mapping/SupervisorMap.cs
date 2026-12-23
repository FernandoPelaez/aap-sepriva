using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class SupervisorMap : IEntityTypeConfiguration<Supervisor>
{
    public void Configure(EntityTypeBuilder<Supervisor> entity)
    {
        entity.ToTable("supervisores", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        entity.Property(x => x.Activo).HasColumnName("activo");
    }
}
