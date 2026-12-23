using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class UsuarioMap : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> entity)
    {
        entity.ToTable("usuarios", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.RolId).HasColumnName("rol_id");
        entity.Property(x => x.NombreCompleto).HasColumnName("nombre_completo");
        entity.Property(x => x.NombreUsuario).HasColumnName("nombre_usuario");
        entity.Property(x => x.Correo).HasColumnName("correo");
        entity.Property(x => x.PasswordHash).HasColumnName("password_hash");
        entity.Property(x => x.Activo).HasColumnName("activo");
        entity.Property(x => x.CreadoEn).HasColumnName("creado_en").ValueGeneratedOnAdd();
        entity.Property(x => x.ActualizadoEn).HasColumnName("actualizado_en").ValueGeneratedOnAddOrUpdate();
    }
}
