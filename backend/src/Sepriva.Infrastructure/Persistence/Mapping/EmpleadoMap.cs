using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal sealed class EmpleadoMap : IEntityTypeConfiguration<Empleado>
{
    public void Configure(EntityTypeBuilder<Empleado> entity)
    {
        entity.ToTable("empleados", "sepriva");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        entity.Property(x => x.NumeroEmpleado).HasColumnName("numero_empleado");
        entity.Property(x => x.NombreCompleto).HasColumnName("nombre_completo");
        entity.Property(x => x.Curp).HasColumnName("curp");
        entity.Property(x => x.Rfc).HasColumnName("rfc");
        entity.Property(x => x.Nss).HasColumnName("nss");
        entity.Property(x => x.Fotografia).HasColumnName("fotografia");
        entity.Property(x => x.FechaNacimiento).HasColumnName("fecha_nacimiento");
        entity.Property(x => x.Domicilio).HasColumnName("domicilio");
        entity.Property(x => x.Telefono).HasColumnName("telefono");
        entity.Property(x => x.ContactoEmergencia).HasColumnName("contacto_emergencia");
        entity.Property(x => x.CreadoEn).HasColumnName("creado_en").ValueGeneratedOnAdd();
        entity.Property(x => x.ActualizadoEn).HasColumnName("actualizado_en").ValueGeneratedOnAddOrUpdate();
    }
}
