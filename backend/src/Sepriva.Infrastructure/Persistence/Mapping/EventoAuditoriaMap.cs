using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class EventoAuditoriaMap : IEntityTypeConfiguration<EventoAuditoria>
{
    public void Configure(EntityTypeBuilder<EventoAuditoria> entity)
    {
        entity.ToTable("auditoria", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.UsuarioId).HasColumnName("usuario_id");
        entity.Property(x => x.Accion).HasColumnName("accion");
        entity.Property(x => x.Entidad).HasColumnName("entidad");
        entity.Property(x => x.EntidadId).HasColumnName("entidad_id");
        entity.Property(x => x.Detalle).HasColumnName("detalle").HasColumnType("jsonb");
        entity.Property(x => x.Fecha).HasColumnName("fecha").ValueGeneratedOnAdd();
    }
}
