using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class EmpresaMap : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> entity)
    {
        entity.ToTable("empresa", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        entity.Property(x => x.Nombre).HasColumnName("nombre");
        entity.Property(x => x.Logotipo).HasColumnName("logotipo");
        entity.Property(x => x.Rfc).HasColumnName("rfc");
        entity.Property(x => x.Domicilio).HasColumnName("domicilio");
        entity.Property(x => x.Telefono).HasColumnName("telefono");
        entity.Property(x => x.Correo).HasColumnName("correo");
    }
}
