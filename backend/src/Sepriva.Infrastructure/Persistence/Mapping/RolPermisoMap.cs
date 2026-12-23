using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class RolPermisoMap : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> entity)
    {
        entity.ToTable("roles_permisos", "sepriva");
        entity.HasKey(x => new { x.RolId, x.PermisoId });
        entity.Property(x => x.RolId).HasColumnName("rol_id");
        entity.Property(x => x.PermisoId).HasColumnName("permiso_id");
    }
}
